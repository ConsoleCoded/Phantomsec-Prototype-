using System;

namespace SecureBackend.Models
{
    public class ModuleExecutionLog
    {
        public int Id { get; set; }
        public int ModuleId { get; set; }
        public DateTime ExecutedAt { get; set; }
        public string? Result { get; set; }

        // Navigation property
        public CustomModule? Module { get; set; }
    }
}
