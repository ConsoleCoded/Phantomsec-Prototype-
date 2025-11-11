using System;
using System.Collections.Generic;

namespace SecureBackend.Models
{
    public class CustomModule
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public int RiskLevel { get; set; } // Low, Medium, High
        public string? Status { get; set; }
        public bool IsSigned { get; set; }
        public DateTime CreatedAt { get; set; }

        // Navigation properties
        public List<ModuleApproval> Approvals { get; set; } = new();
        public List<ModuleExecutionLog> ExecutionLogs { get; set; } = new();
    }
}
