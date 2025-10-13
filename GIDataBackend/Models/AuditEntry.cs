using System;

namespace GIDataBackend.Models
{
    public class AuditEntry
    {
        public int Id { get; set; }
        public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;

        // Information about the actor
        public int? UserId { get; set; }
        public string? Username { get; set; }
        // Optional human-readable name fields to make the audit UI friendlier
        public string? FirstName { get; set; }
        public string? LastName { get; set; }

        // Action (login, logout, download, view, create, delete, update, etc.)
        public string Action { get; set; } = string.Empty;

        // Optional entity information (e.g. "PDF", "Image", "Report", "User")
        public string? Entity { get; set; }
        public string? EntityId { get; set; }

        // Client metadata
        public string? IpAddress { get; set; }
        public string? UserAgent { get; set; }

        // Free-form details or JSON payload
        public string? Details { get; set; }
    }
}
