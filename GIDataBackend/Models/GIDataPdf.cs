using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GIDataBackend.Models
{
    [Table("tbl_GIData_PDFs")]
    public class GIDataPdf
    {
        // Use the PDF directory (full path) as a key since this table does not always have a numeric PK
        [Key]
        [Column("PDF_Directory")]
        public string PdfDirectory { get; set; } = string.Empty;

        [Column("LastName")]
        public string? LastName { get; set; }

        [Column("FirstName")]
        public string? FirstName { get; set; }

        [Column("MRN")]
        public string? MRN { get; set; }

        [Column("DOB")]
        public DateTime? DOB { get; set; }

        [Column("ExamDate")]
        public DateTime? ExamDate { get; set; }

        [Column("Procedure")]
        public string? Procedure { get; set; }

        [Column("Attending")]
        public string? Attending { get; set; }

        [Column("PDFSource")]
        public string? PDFSource { get; set; }

        [Column("Facility")]
        public string? Facility { get; set; }
    }
}
