namespace GIDataBackend.DTOs
{
    public class GIDataReportDto
    {
        public int ProcedureID { get; set; }
        public int? PatientId { get; set; }
        public string? LastName { get; set; }
        public string? FirstName { get; set; }
        public string? MRN { get; set; }
        public DateTime? DOB { get; set; }  // Changed from string to DateTime
        public DateTime? ExamDate { get; set; }
        public string? ProcedureType { get; set; }
        public string? Attending { get; set; }
        public string? ImageDirectory { get; set; }
        public short? ImageCount { get; set; }
        public string? RPTImages { get; set; }
        public string? Report { get; set; }
        public string? VideoDirectory { get; set; }
        public int? VideoCount { get; set; }
    public string? Facility { get; set; }
        public bool? ImageFound { get; set; }
        public bool? VideoFound { get; set; }
        public bool? PDFFound { get; set; }
        public bool? InfoFileFound { get; set; }
        public string? PDFDirectory { get; set; }
        public string? PDFFileName { get; set; }
        public string? Department { get; set; }
        public string? Impressions { get; set; }
    }

    public class CreateGIDataReportDto
    {
        public int? PatientId { get; set; }
        public string? LastName { get; set; }
        public string? FirstName { get; set; }
        public string? MRN { get; set; }
        public DateTime? DOB { get; set; }  // Changed from string to DateTime
        public DateTime? ExamDate { get; set; }
        public string? ProcedureType { get; set; }
        public string? Attending { get; set; }
        public string? ImageDirectory { get; set; }
        public short? ImageCount { get; set; }
        public string? RPTImages { get; set; }
        public string? Report { get; set; }
        public string? VideoDirectory { get; set; }
        public int? VideoCount { get; set; }
    public string? Facility { get; set; }
        public bool? ImageFound { get; set; }
        public bool? VideoFound { get; set; }
        public bool? PDFFound { get; set; }
        public bool? InfoFileFound { get; set; }
        public string? PDFDirectory { get; set; }
        public string? PDFFileName { get; set; }
        public string? Department { get; set; }
        public string? Impressions { get; set; }
    }

    public class UpdateGIDataReportDto
    {
        public int? PatientId { get; set; }
        public string? LastName { get; set; }
        public string? FirstName { get; set; }
        public string? MRN { get; set; }
        public DateTime? DOB { get; set; }  // Changed from string to DateTime
        public DateTime? ExamDate { get; set; }
        public string? ProcedureType { get; set; }
        public string? Attending { get; set; }
        public string? ImageDirectory { get; set; }
        public short? ImageCount { get; set; }
        public string? RPTImages { get; set; }
        public string? Report { get; set; }
        public string? VideoDirectory { get; set; }
        public int? VideoCount { get; set; }
    public string? Facility { get; set; }
        public bool? ImageFound { get; set; }
        public bool? VideoFound { get; set; }
        public bool? PDFFound { get; set; }
        public bool? InfoFileFound { get; set; }
        public string? PDFDirectory { get; set; }
        public string? PDFFileName { get; set; }
        public string? Department { get; set; }
        public string? Impressions { get; set; }
    }
}