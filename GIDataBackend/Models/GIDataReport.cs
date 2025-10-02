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
        
    // The following properties correspond to large text columns in the DB.
    // Temporarily mark them as NotMapped to avoid startup errors when the
    // production DB doesn't contain these columns. We'll remap them once the
    // actual schema is provided.
    [NotMapped]
    public string? RPTImages { get; set; }

    [NotMapped]
    public string? Report { get; set; }
        
        [Column("Video_Directory")]
        [StringLength(510)]
        public string? VideoDirectory { get; set; }
        
        [Column("Video_Count")]
        public int? VideoCount { get; set; }
        
    [Column("Facility")]
    [StringLength(30)]
    public string? Facility { get; set; }

        [Column("Image_Found")]
        public bool? ImageFound { get; set; }

        [Column("Video_Found")]
        public bool? VideoFound { get; set; }

        [Column("PDF_Found")]
        public bool? PDFFound { get; set; }

        [Column("InfoFileFound")]
        public bool? InfoFileFound { get; set; }

        [Column("PDF_Directory")]
        [StringLength(256)]
        public string? PDFDirectory { get; set; }

        [Column("PDF_FileName")]
        [StringLength(200)]
        public string? PDFFileName { get; set; }

        [Column("Department")]
        [StringLength(100)]
        public string? Department { get; set; }

        [Column("Impressions")]
        public string? Impressions { get; set; }
    }
}