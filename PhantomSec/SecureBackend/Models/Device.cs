using System;
using System.Collections.Generic;

namespace SecureBackend.Models
{
    public class Device
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public string? SerialNumber { get; set; }
        public string? Status { get; set; }
        public DateTime RegisteredAt { get; set; }

        // Authentication properties
        public string DeviceId { get; set; } = string.Empty;
        public string DeviceSecret { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
        public string? IpWhitelist { get; set; }
        public DateTime? LastSeen { get; set; }
        public string? LastIpAddress { get; set; }

        // Navigation property
        public List<SecurityAlert> Alerts { get; set; } = new();
    }
}