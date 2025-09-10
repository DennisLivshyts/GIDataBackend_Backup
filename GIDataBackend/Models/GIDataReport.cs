using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GIDataBackend.Models
{
    [Table("tbl_GIData_Report")]
    public class GIDataReport
    {
        [Key]
        [Column("ProcedureID")]
        public int ProcedureID { get; set; }
        
        [Column("patient_id")]
        public int? PatientId { get; set; }
        
        [Column("LastName")]
        [StringLength(180)]
        public string? LastName { get; set; }
        
        [Column("FirstName")]
        [StringLength(40)]
        public string? FirstName { get; set; }
        
        [Column("MRN")]
        [StringLength(30)]
        public string? MRN { get; set; }
        
        [Column("DOB")]
        public DateTime? DOB { get; set; }  // Changed from string to DateTime
        
        [Column("ExamDate")]
        public DateTime? ExamDate { get; set; }
        
        [Column("ProcedureType")]
        [StringLength(200)]
        public string? ProcedureType { get; set; }
        
        [Column("Attending")]
        [StringLength(250)]
        public string? Attending { get; set; }
        
        [Column("Image_Directory")]
        [StringLength(256)]
        public string? ImageDirectory { get; set; }
        
        [Column("Image_Count")]
        public short? ImageCount { get; set; }
        
        [Column("RPT_Images")]
        public string? RPTImages { get; set; }  // Changed to string (nvarchar(-1) = nvarchar(max))
        
        [Column("Report")]
        public string? Report { get; set; }  // Changed to string (nvarchar(-1) = nvarchar(max))
        
        [Column("Video_Directory")]
        [StringLength(510)]
        public string? VideoDirectory { get; set; }
        
        [Column("Video_Count")]
        public int? VideoCount { get; set; }
        
        [Column("Facility")]
        [StringLength(60)]
        public string? Facility { get; set; }
        
        [Column("Image_Found")]
        [StringLength(10)]
        public string? ImageFound { get; set; }  // Changed from bool to string
        
        [Column("Video_Found")]
        [StringLength(10)]
        public string? VideoFound { get; set; }  // Changed from bool to string
        
        [Column("PDF_Found")]
        [StringLength(10)]
        public string? PDFFound { get; set; }  // Changed from bool to string
        
        [Column("InfoFileFound")]
        public string? InfoFileFound { get; set; }  // Changed from bool to string (nvarchar(-1) = nvarchar(max))
    }
}