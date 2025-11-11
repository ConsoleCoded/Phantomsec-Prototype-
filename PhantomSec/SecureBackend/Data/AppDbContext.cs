using Microsoft.EntityFrameworkCore;
using SecureBackend.Models;

namespace SecureBackend.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        // Add DbSets for all models
        public DbSet<Device> Devices { get; set; }
        public DbSet<DeviceAuth> DeviceAuths { get; set; }
        public DbSet<CustomModule> CustomModules { get; set; }
        public DbSet<ModuleApproval> ModuleApprovals { get; set; }
        public DbSet<ModuleExecutionLog> ModuleExecutionLogs { get; set; }
        public DbSet<SecurityAlert> SecurityAlerts { get; set; }
        public DbSet<AuditLog> AuditLogs { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // ===== Device Configuration =====
            modelBuilder.Entity<Device>()
                .HasIndex(d => d.DeviceId)
                .IsUnique();

            modelBuilder.Entity<Device>()
                .HasIndex(d => d.SerialNumber)
                .IsUnique();

            // ===== DeviceAuth Configuration =====
            modelBuilder.Entity<DeviceAuth>()
                .HasIndex(da => da.DeviceId);

            modelBuilder.Entity<DeviceAuth>()
                .HasIndex(da => da.JwtToken);

            modelBuilder.Entity<DeviceAuth>()
                .HasIndex(da => da.RefreshToken);

            modelBuilder.Entity<DeviceAuth>()
                .HasIndex(da => new { da.DeviceId, da.IsRevoked });

            // DeviceAuth to Device relationship
            modelBuilder.Entity<DeviceAuth>()
                .HasOne(da => da.Device)
                .WithMany()
                .HasForeignKey(da => da.DeviceTableId)
                .OnDelete(DeleteBehavior.Cascade);

            // ===== ModuleApproval Configuration =====
            // ModuleApproval linked to CustomModule
            modelBuilder.Entity<ModuleApproval>()
                .HasOne(ma => ma.Module)
                .WithMany(m => m.Approvals)
                .HasForeignKey(ma => ma.ModuleId)
                .OnDelete(DeleteBehavior.Cascade);

            // ===== ModuleExecutionLog Configuration =====
            // ModuleExecutionLog linked to CustomModule
            modelBuilder.Entity<ModuleExecutionLog>()
                .HasOne(log => log.Module)
                .WithMany(m => m.ExecutionLogs)
                .HasForeignKey(log => log.ModuleId)
                .OnDelete(DeleteBehavior.Cascade);

            // ===== SecurityAlert Configuration =====
            // SecurityAlert linked to Device
            modelBuilder.Entity<SecurityAlert>()
                .HasOne(sa => sa.Device)
                .WithMany(d => d.Alerts)
                .HasForeignKey(sa => sa.DeviceId)
                .OnDelete(DeleteBehavior.Cascade);

            // Index for faster alert queries
            modelBuilder.Entity<SecurityAlert>()
                .HasIndex(sa => sa.Severity);

            modelBuilder.Entity<SecurityAlert>()
                .HasIndex(sa => sa.CreatedAt);

            // ===== AuditLog Configuration =====
            // Index for faster audit log queries
            modelBuilder.Entity<AuditLog>()
                .HasIndex(al => al.Timestamp);

            modelBuilder.Entity<AuditLog>()
                .HasIndex(al => al.Action);
        }
    }
}