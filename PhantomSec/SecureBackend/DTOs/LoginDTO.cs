using System.ComponentModel.DataAnnotations;

namespace SecureBackend.DTOs
{
    // Login request DTO
    public class LoginDTO
    {
        [Required(ErrorMessage = "Username is required")]
        [MaxLength(50)]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required")]
        [MinLength(6, ErrorMessage = "Password must be at least 6 characters")]
        public string Password { get; set; } = string.Empty;
    }

    // Login response DTO
    public class LoginResponseDTO
    {
        public bool Success { get; set; }
        public string? Token { get; set; }
        public string? Message { get; set; }
        public string? Username { get; set; }
        public string? Role { get; set; }
        public DateTime? ExpiresAt { get; set; }
    }

    // Device authentication request DTO
    public class DeviceAuthDTO
    {
        [Required(ErrorMessage = "Device ID is required")]
        public string DeviceId { get; set; } = string.Empty;

        [Required(ErrorMessage = "Device secret is required")]
        public string DeviceSecret { get; set; } = string.Empty;
    }

    // Device authentication response DTO
    public class DeviceAuthResponseDTO
    {
        public bool Success { get; set; }
        public string? Token { get; set; }
        public string? RefreshToken { get; set; }
        public string? Message { get; set; }
        public string? DeviceId { get; set; }
        public DateTime? ExpiresAt { get; set; }
        public DateTime? RefreshTokenExpiresAt { get; set; }
    }

    // Token refresh request DTO
    public class RefreshTokenDTO
    {
        [Required(ErrorMessage = "Device ID is required")]
        public string DeviceId { get; set; } = string.Empty;

        [Required(ErrorMessage = "Refresh token is required")]
        public string RefreshToken { get; set; } = string.Empty;
    }

    // Token refresh response DTO
    public class RefreshTokenResponseDTO
    {
        public bool Success { get; set; }
        public string? Token { get; set; }
        public string? RefreshToken { get; set; }
        public string? Message { get; set; }
        public DateTime? ExpiresAt { get; set; }
        public DateTime? RefreshTokenExpiresAt { get; set; }
    }

    // Register user DTO
    public class RegisterDTO
    {
        [Required(ErrorMessage = "Username is required")]
        [MaxLength(50)]
        [RegularExpression(@"^[a-zA-Z0-9_]+$", ErrorMessage = "Username can only contain letters, numbers, and underscores")]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required")]
        [MinLength(8, ErrorMessage = "Password must be at least 8 characters")]
        [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*?&])[A-Za-z\d@$!%*?&]", 
            ErrorMessage = "Password must contain uppercase, lowercase, number, and special character")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email format")]
        public string Email { get; set; } = string.Empty;

        [MaxLength(20)]
        public string? Role { get; set; } = "user"; // Default role
    }

    // Register device DTO
    public class RegisterDeviceDTO
    {
        [Required(ErrorMessage = "Device ID is required")]
        [MaxLength(100)]
        public string DeviceId { get; set; } = string.Empty;

        [Required(ErrorMessage = "Device name is required")]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(100)]
        public string? SerialNumber { get; set; }

        public string? IpWhitelist { get; set; } // Comma-separated IPs

        [MaxLength(20)]
        public string Status { get; set; } = "Active";
    }

    // Register device response DTO
    public class RegisterDeviceResponseDTO
    {
        public bool Success { get; set; }
        public string? Message { get; set; }
        public string? DeviceId { get; set; }
        public string? DeviceSecret { get; set; } // Only returned once during registration
    }

    // Change password DTO
    public class ChangePasswordDTO
    {
        [Required(ErrorMessage = "Current password is required")]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "New password is required")]
        [MinLength(8, ErrorMessage = "Password must be at least 8 characters")]
        public string NewPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Confirm password is required")]
        [Compare("NewPassword", ErrorMessage = "Passwords do not match")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}