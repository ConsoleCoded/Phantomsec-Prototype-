using System;
using System.ComponentModel.DataAnnotations;

namespace SecureBackend.Models
{
    public class SecurityAlert
    {
        public int Id { get; set; }
        
        public int DeviceId { get; set; }
        
        [Required]
        [MaxLength(100)]
        public string AlertType { get; set; } = string.Empty;
        
        [Required]
        public string Description { get; set; } = string.Empty;
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        // Alert severity levels
        [Required]
        [MaxLength(20)]
        public string Severity { get; set; } = "Medium"; // Critical, High, Medium, Low, Info
        
        // Alert status
        [MaxLength(20)]
        public string Status { get; set; } = "Open"; // Open, Acknowledged, Resolved, Dismissed
        
        // Additional context
        public string? SourceIp { get; set; }
        public string? UserAgent { get; set; }
        public string? AdditionalData { get; set; } // JSON string for flexible data storage
        
        // Tracking
        public DateTime? AcknowledgedAt { get; set; }
        public string? AcknowledgedBy { get; set; }
        public DateTime? ResolvedAt { get; set; }
        public string? ResolvedBy { get; set; }
        public string? ResolutionNotes { get; set; }
        
        // Risk scoring
        public int RiskScore { get; set; } = 0; // 0-100 scale
        
        // Alert categorization
        public bool IsAutomated { get; set; } = true; // Was this alert automatically generated?
        public bool RequiresAction { get; set; } = false;
        public bool IsFalsePositive { get; set; } = false;
        
        // Reference to related alerts
        public int? ParentAlertId { get; set; }
        public string? CorrelationId { get; set; } // Group related alerts
        
        // Navigation property
        public Device? Device { get; set; }
        
        // Helper methods
        public bool IsOpen() => Status == "Open";
        public bool IsCritical() => Severity == "Critical";
        public bool IsHighPriority() => Severity == "Critical" || Severity == "High";
        
        public void Acknowledge(string acknowledgedBy)
        {
            Status = "Acknowledged";
            AcknowledgedAt = DateTime.UtcNow;
            AcknowledgedBy = acknowledgedBy;
        }
        
        public void Resolve(string resolvedBy, string? notes = null)
        {
            Status = "Resolved";
            ResolvedAt = DateTime.UtcNow;
            ResolvedBy = resolvedBy;
            ResolutionNotes = notes;
        }
        
        public void Dismiss(string dismissedBy, string? reason = null)
        {
            Status = "Dismissed";
            ResolvedAt = DateTime.UtcNow;
            ResolvedBy = dismissedBy;
            ResolutionNotes = reason;
            IsFalsePositive = true;
        }
    }
    
    // Alert type constants
    public static class AlertTypes
    {
        public const string UnauthorizedAccess = "Unauthorized Access";
        public const string BruteForceAttempt = "Brute Force Attempt";
        public const string AnomalousActivity = "Anomalous Activity";
        public const string DeviceOffline = "Device Offline";
        public const string DeviceCompromised = "Device Compromised";
        public const string InvalidCredentials = "Invalid Credentials";
        public const string IpWhitelistViolation = "IP Whitelist Violation";
        public const string TokenRevoked = "Token Revoked";
        public const string RateLimitExceeded = "Rate Limit Exceeded";
        public const string MaliciousPayload = "Malicious Payload Detected";
        public const string ConfigurationChanged = "Configuration Changed";
        public const string FirmwareUpdate = "Firmware Update";
        public const string SystemError = "System Error";
        public const string NetworkIssue = "Network Issue";
        public const string DataExfiltration = "Data Exfiltration Attempt";
    }
    
    // Severity levels
    public static class AlertSeverity
    {
        public const string Critical = "Critical";
        public const string High = "High";
        public const string Medium = "Medium";
        public const string Low = "Low";
        public const string Info = "Info";
    }
    
    // Alert status values
    public static class AlertStatus
    {
        public const string Open = "Open";
        public const string Acknowledged = "Acknowledged";
        public const string Resolved = "Resolved";
        public const string Dismissed = "Dismissed";
    }
}