using System;
using System.Text.Json.Serialization;

namespace GIDataBackend.DTOs
{
    public class GIDataReportDto
    {
        public int ProcedureID { get; set; }
        public int? PatientId { get; set; }
        public string? LastName { get; set; }
        public string? FirstName { get; set; }
        public string? MRN { get; set; }
        public DateTime? DOB { get; set; }
        public DateTime? ExamDate { get; set; }
        public string? ProcedureType { get; set; }
        public string? Attending { get; set; }
        public string? ImageDirectory { get; set; }
        public short? ImageCount { get; set; }
        public string? VideoDirectory { get; set; }
        public int? VideoCount { get; set; }
        public string? Facility { get; set; }
        public bool? ImageFound { get; set; }
        public bool? VideoFound { get; set; }
        public bool? PDFFound { get; set; }
        public bool? InfoFileFound { get; set; }
        public string? PDFDirectory { get; set; }
        public string? PDFFileName { get; set; }
        public string? RPTImages { get; set; }
        public string? Report { get; set; }
        public string? Department { get; set; }
    [JsonPropertyName("impressions")]
    public string? Impressions { get; set; }

    // Preserve the original stored impressions text (untrimmed) so frontend
    // can display the exact DB value when requested. Serialized as camelCase
    // to match the React component expectation (`impressionsRaw`).
    [JsonPropertyName("impressionsRaw")]
    public string? ImpressionsRaw { get; set; }
    }
}