using System;

namespace SecureBackend.Models
{
    public class ModuleApproval
    {
        public int Id { get; set; }
        public int ModuleId { get; set; }
        public string? ApprovedBy { get; set; }
        public DateTime ApprovedAt { get; set; }
        public string? Role { get; set; }

        // Navigation property
        public CustomModule? Module { get; set; }
    }
}
