using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using SecureBackend.Hubs;
using SecureBackend.Services;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// --------------------------------------------------
// 1️⃣ Configure JWT Authentication
// --------------------------------------------------
var jwtKey = builder.Configuration["Jwt:SecretKey"] ?? builder.Configuration["Jwt:Key"];
if (string.IsNullOrEmpty(jwtKey))
{
    throw new InvalidOperationException("JWT key is missing! Please set 'Jwt:SecretKey' or 'Jwt:Key' in appsettings.json");
}

var key = Encoding.UTF8.GetBytes(jwtKey);

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false; // Set to true in production
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(key),
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "PhantomSecServer",
        ValidAudience = builder.Configuration["Jwt:Audience"] ?? "PhantomSecClient",
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromMinutes(5)
    };

    options.Events = new JwtBearerEvents
    {
        OnAuthenticationFailed = context =>
        {
            var logger = context.HttpContext.RequestServices
                .GetRequiredService<ILogger<Program>>();
            logger.LogWarning("❌ JWT Authentication failed: {error}", context.Exception.Message);

            if (context.Exception is SecurityTokenExpiredException)
                context.Response.Headers.Append("Token-Expired", "true");

            return Task.CompletedTask;
        },
        OnTokenValidated = context =>
        {
            var logger = context.HttpContext.RequestServices
                .GetRequiredService<ILogger<Program>>();
            var deviceId = context.Principal?.FindFirst("device_id")?.Value ?? "Unknown";
            logger.LogInformation("✅ JWT token validated for device: {deviceId}", deviceId);
            return Task.CompletedTask;
        },
        OnMessageReceived = context =>
        {
            var accessToken = context.Request.Query["access_token"];
            var path = context.HttpContext.Request.Path;
            if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/vlanhub"))
                context.Token = accessToken;
            return Task.CompletedTask;
        }
    };
});

builder.Services.AddAuthorization();

// --------------------------------------------------
// 2️⃣ Configure CORS (for API + SignalR)
// --------------------------------------------------
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins(
            "http://localhost:3000",
            "http://localhost:5173",
            "https://yourdomain.com"
        )
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials();
    });

    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// --------------------------------------------------
// 3️⃣ Register Services
// --------------------------------------------------
builder.Services.AddScoped<AuthService>();
builder.Services.AddSingleton<IServiceScopeFactory>(sp => sp.GetRequiredService<IServiceScopeFactory>());
builder.Services.AddSingleton<VirtualLanService>();
builder.Services.AddSingleton<AgentStore>();
builder.Services.AddHostedService<MqttClientService>();

// --------------------------------------------------
// 4️⃣ SignalR + Controllers
// --------------------------------------------------
builder.Services.AddSignalR(options =>
{
    options.EnableDetailedErrors = builder.Environment.IsDevelopment();
    options.MaximumReceiveMessageSize = 102400;
    options.HandshakeTimeout = TimeSpan.FromSeconds(15);
    options.KeepAliveInterval = TimeSpan.FromSeconds(15);
    options.ClientTimeoutInterval = TimeSpan.FromSeconds(30);
});

builder.Services.AddControllers();

// --------------------------------------------------
// 5️⃣ Swagger
// --------------------------------------------------
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "PhantomSec API",
        Version = "v1.0",
        Description = "Secure Backend API with JWT, MQTT, and VirtualLAN",
        Contact = new OpenApiContact
        {
            Name = "PhantomSec Team",
            Email = "support@phantomsec.com"
        }
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = @"JWT Authorization header using the Bearer scheme.
                      Enter 'Bearer' [space] and then your token.
                      Example: 'Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...'",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer",
        BearerFormat = "JWT"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            new List<string>()
        }
    });
});

// --------------------------------------------------
// 6️⃣ Build the Application
// --------------------------------------------------
var app = builder.Build();

// --------------------------------------------------
// 7️⃣ Configure Middleware
// --------------------------------------------------
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "PhantomSec API v1");
        c.RoutePrefix = "swagger";
        c.DocumentTitle = "PhantomSec API Documentation";
    });

    app.Logger.LogInformation("🔧 Running in Development mode");
}
else
{
    app.UseHttpsRedirection();
    app.Logger.LogInformation("🔒 Running in Production mode with HTTPS");
}

app.UseRouting();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

// --------------------------------------------------
// 8️⃣ Map Endpoints
// --------------------------------------------------
app.MapControllers();
app.MapHub<VlanHub>("/vlanhub");

app.MapGet("/", () => new
{
    status = "running",
    service = "PhantomSec Backend API",
    version = "v1.0",
    timestamp = DateTime.UtcNow,
    endpoints = new
    {
        swagger = "/swagger",
        api = "/api",
        signalr = "/vlanhub",
        health = "/health"
    }
}).WithName("Root").WithTags("Health").AllowAnonymous();

app.MapGet("/health", () => Results.Ok(new
{
    status = "healthy",
    timestamp = DateTime.UtcNow,
    uptime = DateTime.UtcNow - System.Diagnostics.Process.GetCurrentProcess().StartTime.ToUniversalTime()
})).WithName("HealthCheck").WithTags("Health").AllowAnonymous();

// --------------------------------------------------
// 9️⃣ Run the Application
// --------------------------------------------------
app.Logger.LogInformation("🚀 PhantomSec Backend started successfully!");
app.Logger.LogInformation("🔐 JWT Authentication: Enabled");
app.Logger.LogInformation("📡 MQTT Client Service: Running");
app.Logger.LogInformation("🔌 SignalR Hub: /vlanhub");
app.Logger.LogInformation("🌐 Listening on: {urls}", string.Join(", ", app.Urls));

app.Run();
