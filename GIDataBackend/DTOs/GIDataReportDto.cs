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
        public string? ImageFound { get; set; }  // Changed from bool to string
        public string? VideoFound { get; set; }  // Changed from bool to string
        public string? PDFFound { get; set; }    // Changed from bool to string
        public string? InfoFileFound { get; set; }  // Changed from bool to string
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
        public string? ImageFound { get; set; }  // Changed from bool to string
        public string? VideoFound { get; set; }  // Changed from bool to string
        public string? PDFFound { get; set; }    // Changed from bool to string
        public string? InfoFileFound { get; set; }  // Changed from bool to string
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
        public string? ImageFound { get; set; }  // Changed from bool to string
        public string? VideoFound { get; set; }  // Changed from bool to string
        public string? PDFFound { get; set; }    // Changed from bool to string
        public string? InfoFileFound { get; set; }  // Changed from bool to string
    }
}