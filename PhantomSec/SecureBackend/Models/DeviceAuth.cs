using System;

namespace SecureBackend.Models
{
    public class DeviceAuth
    {
        public int Id { get; set; }
        public string DeviceId { get; set; } = string.Empty;
        public string JwtToken { get; set; } = string.Empty;
        public string LastKnownIP { get; set; } = string.Empty;
        public DateTime Expiry { get; set; }
        public DateTime IssuedAt { get; set; } = DateTime.UtcNow;
        public DateTime? RevokedAt { get; set; }
        public bool IsRevoked { get; set; } = false;
        public string? RevokeReason { get; set; }
        public string? RefreshToken { get; set; }
        public DateTime? RefreshTokenExpiry { get; set; }
        
        // Navigation property to Device
        public int DeviceTableId { get; set; }
        public Device? Device { get; set; }
        
        // Helper method to check if token is valid
        public bool IsValid()
        {
            return !IsRevoked && DateTime.UtcNow < Expiry;
        }
        
        // Helper method to check if refresh token is valid
        public bool CanRefresh()
        {
            return !string.IsNullOrEmpty(RefreshToken) 
                   && RefreshTokenExpiry.HasValue 
                   && DateTime.UtcNow < RefreshTokenExpiry.Value 
                   && !IsRevoked;
        }
    }
}