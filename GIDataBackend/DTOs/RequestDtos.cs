namespace GIDataBackend.DTOs
{
    public class ServeVideoRequest { public string Path { get; set; } = string.Empty; }
    public class GetImageLegacyRequest { public string FilePath { get; set; } = string.Empty; }
    public class PdfByPathRequest { public int ProcedureId { get; set; } public string Path { get; set; } = string.Empty; }
    public class DebugResolveRequest { public int? ProcedureId { get; set; } public string? Path { get; set; } }

    public class GetAllReportsRequest { public string? UserId { get; set; } }
    public class EffectiveTableRequest { public string? UserId { get; set; } }

    public class AuditQueryRequest
    {
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 50;
        public string? Username { get; set; }
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? Entity { get; set; }
        public string? Action { get; set; }
        public string? Since { get; set; }
    }
}