using Microsoft.EntityFrameworkCore;
using GIDataBackend.Models;

namespace GIDataBackend.Data
{
    public class GIDataContext : DbContext
    {
        public GIDataContext(DbContextOptions<GIDataContext> options) : base(options)
        {
        }

        public DbSet<GIDataReport> GIDataReports { get; set; }
    public DbSet<GIDataReportPedi> GIDataReportsPedi { get; set; }
    public DbSet<GIDataReportNonPedi> GIDataReportsNonPedi { get; set; }
    public DbSet<GIDataReportAll> GIDataReportsAll { get; set; }
        public DbSet<User> Users { get; set; }
    public DbSet<FilterGroup> FilterGroups { get; set; }
        public DbSet<UserGroup> UserGroups { get; set; }
    public DbSet<GIDataBackend.Models.GIDataPdf> GIDataPdfs { get; set; }
        public DbSet<GIDataBackend.Models.AuditEntry> AuditEntries { get; set; }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure the entity mapping
            modelBuilder.Entity<GIDataReport>(entity =>
            {
                entity.ToTable("tbl_GIData_Report");
                entity.HasKey(e => e.ProcedureID);

                // Configure the primary key column
                entity.Property(e => e.ProcedureID)
                    .HasColumnName("ProcedureID")
                    .ValueGeneratedNever(); // Since there's no identity column based on your schema

                // Configure DateTime columns to handle SQL Server date/datetime types
                entity.Property(e => e.DOB)
                    .HasColumnType("date");

                entity.Property(e => e.ExamDate)
                    .HasColumnType("date");

                // Configure smallint column for Image_Count
                entity.Property(e => e.ImageCount)
                    .HasColumnType("smallint");

                // NOTE: RPTImages and Report are currently not mapped because the
                // production database appears to be missing these columns. The
                // properties are marked [NotMapped] in the entity. If your DB has
                // these columns, remove the [NotMapped] attributes and re-add
                // mapping here as nvarchar(max).

                // Facility is a varchar in the production DB according to the
                // screenshot; map as nvarchar(30) to match.
                entity.Property(e => e.Facility)
                    .HasColumnName("Facility")
                    .HasMaxLength(30)
                    .HasColumnType("nvarchar(30)");

                // Found flags are stored as bit in DB
                entity.Property(e => e.ImageFound)
                    .HasColumnName("Image_Found")
                    .HasColumnType("bit");

                entity.Property(e => e.VideoFound)
                    .HasColumnName("Video_Found")
                    .HasColumnType("bit");

                entity.Property(e => e.PDFFound)
                    .HasColumnName("PDF_Found")
                    .HasColumnType("bit");

                entity.Property(e => e.InfoFileFound)
                    .HasColumnName("InfoFileFound")
                    .HasColumnType("bit");

                entity.Property(e => e.PDFDirectory)
                    .HasColumnName("PDF_Directory")
                    .HasMaxLength(256);

                entity.Property(e => e.PDFFileName)
                    .HasColumnName("PDF_FileName")
                    .HasMaxLength(200);

                entity.Property(e => e.Department)
                    .HasColumnName("Department")
                    .HasMaxLength(100);

                entity.Property(e => e.Impressions)
                    .HasColumnName("Impressions")
                    .HasColumnType("nvarchar(max)");
            });
            modelBuilder.Entity<User>(entity =>
            {
                entity.ToTable("Users");
                entity.HasKey(u => u.Id);
                entity.HasIndex(u => u.Username).IsUnique();
                entity.Property(u => u.Username).IsRequired().HasMaxLength(256);
                entity.Property(u => u.Email).HasMaxLength(256);
                entity.Property(u => u.Title).HasMaxLength(128);
                entity.Property(u => u.FirstName).HasMaxLength(128);
                entity.Property(u => u.LastName).HasMaxLength(128);
                entity.Property(u => u.IsAdmin).HasDefaultValue(false);
            });

            // Partitioned tables mapping
            modelBuilder.Entity<GIDataReportPedi>(entity =>
            {
                entity.ToTable("tbl_GIData_Report_Pedi");
                entity.HasKey(e => e.ProcedureID);
                entity.Property(e => e.ProcedureID).HasColumnName("ProcedureID").ValueGeneratedNever();
                entity.Property(e => e.DOB).HasColumnType("date");
                entity.Property(e => e.ExamDate).HasColumnType("date");
                entity.Property(e => e.ImageCount).HasColumnType("smallint");
                entity.Property(e => e.Facility).HasColumnName("Facility").HasMaxLength(30).HasColumnType("nvarchar(30)");
                entity.Property(e => e.PDFDirectory).HasColumnName("PDF_Directory").HasMaxLength(256);
                entity.Property(e => e.PDFFileName).HasColumnName("PDF_FileName").HasMaxLength(200);
                entity.Property(e => e.VideoDirectory).HasColumnName("Video_Directory").HasMaxLength(510);
                entity.Property(e => e.ImageDirectory).HasColumnName("Image_Directory").HasMaxLength(256);
                entity.Property(e => e.Attending).HasColumnName("Attending").HasMaxLength(250);
                entity.Property(e => e.ProcedureType).HasColumnName("ProcedureType").HasMaxLength(200);
                entity.Property(e => e.LastName).HasColumnName("LastName").HasMaxLength(180);
                entity.Property(e => e.FirstName).HasColumnName("FirstName").HasMaxLength(40);
                entity.Property(e => e.MRN).HasColumnName("MRN").HasMaxLength(30);
                entity.Property(e => e.ImageFound).HasColumnName("Image_Found").HasColumnType("bit");
                entity.Property(e => e.VideoFound).HasColumnName("Video_Found").HasColumnType("bit");
                entity.Property(e => e.PDFFound).HasColumnName("PDF_Found").HasColumnType("bit");
                entity.Property(e => e.InfoFileFound).HasColumnName("InfoFileFound").HasColumnType("bit");
                entity.Property(e => e.Impressions).HasColumnName("Impressions").HasColumnType("nvarchar(max)");
            });

            modelBuilder.Entity<GIDataReportNonPedi>(entity =>
            {
                entity.ToTable("tbl_GIData_Report_NonPedi");
                entity.HasKey(e => e.ProcedureID);
                entity.Property(e => e.ProcedureID).HasColumnName("ProcedureID").ValueGeneratedNever();
                entity.Property(e => e.DOB).HasColumnType("date");
                entity.Property(e => e.ExamDate).HasColumnType("date");
                entity.Property(e => e.ImageCount).HasColumnType("smallint");
                entity.Property(e => e.Facility).HasColumnName("Facility").HasMaxLength(30).HasColumnType("nvarchar(30)");
                entity.Property(e => e.PDFDirectory).HasColumnName("PDF_Directory").HasMaxLength(256);
                entity.Property(e => e.PDFFileName).HasColumnName("PDF_FileName").HasMaxLength(200);
                entity.Property(e => e.VideoDirectory).HasColumnName("Video_Directory").HasMaxLength(510);
                entity.Property(e => e.ImageDirectory).HasColumnName("Image_Directory").HasMaxLength(256);
                entity.Property(e => e.Attending).HasColumnName("Attending").HasMaxLength(250);
                entity.Property(e => e.ProcedureType).HasColumnName("ProcedureType").HasMaxLength(200);
                entity.Property(e => e.LastName).HasColumnName("LastName").HasMaxLength(180);
                entity.Property(e => e.FirstName).HasColumnName("FirstName").HasMaxLength(40);
                entity.Property(e => e.MRN).HasColumnName("MRN").HasMaxLength(30);
                entity.Property(e => e.ImageFound).HasColumnName("Image_Found").HasColumnType("bit");
                entity.Property(e => e.VideoFound).HasColumnName("Video_Found").HasColumnType("bit");
                entity.Property(e => e.PDFFound).HasColumnName("PDF_Found").HasColumnType("bit");
                entity.Property(e => e.InfoFileFound).HasColumnName("InfoFileFound").HasColumnType("bit");
                entity.Property(e => e.Impressions).HasColumnName("Impressions");
            });

            modelBuilder.Entity<GIDataReportAll>(entity =>
            {
                entity.ToTable("tbl_GIData_Report_All");
                entity.HasKey(e => e.ProcedureID);
                entity.Property(e => e.ProcedureID).HasColumnName("ProcedureID").ValueGeneratedNever();
                entity.Property(e => e.DOB).HasColumnType("date");
                entity.Property(e => e.ExamDate).HasColumnType("date");
                entity.Property(e => e.ImageCount).HasColumnType("smallint");
                entity.Property(e => e.Facility).HasColumnName("Facility").HasMaxLength(30).HasColumnType("nvarchar(30)");
                entity.Property(e => e.PDFDirectory).HasColumnName("PDF_Directory").HasMaxLength(256);
                entity.Property(e => e.PDFFileName).HasColumnName("PDF_FileName").HasMaxLength(200);
                entity.Property(e => e.VideoDirectory).HasColumnName("Video_Directory").HasMaxLength(510);
                entity.Property(e => e.ImageDirectory).HasColumnName("Image_Directory").HasMaxLength(256);
                entity.Property(e => e.Attending).HasColumnName("Attending").HasMaxLength(250);
                entity.Property(e => e.ProcedureType).HasColumnName("ProcedureType").HasMaxLength(200);
                entity.Property(e => e.LastName).HasColumnName("LastName").HasMaxLength(180);
                entity.Property(e => e.FirstName).HasColumnName("FirstName").HasMaxLength(40);
                entity.Property(e => e.MRN).HasColumnName("MRN").HasMaxLength(30);
                entity.Property(e => e.ImageFound).HasColumnName("Image_Found").HasColumnType("bit");
                entity.Property(e => e.VideoFound).HasColumnName("Video_Found").HasColumnType("bit");
                entity.Property(e => e.PDFFound).HasColumnName("PDF_Found").HasColumnType("bit");
                entity.Property(e => e.InfoFileFound).HasColumnName("InfoFileFound").HasColumnType("bit");
                entity.Property(e => e.Impressions).HasColumnName("Impressions");
            });
            // FilterGroups and related entities
            modelBuilder.Entity<FilterGroup>(entity =>
            {
                entity.ToTable("FilterGroups");
                entity.HasKey(f => f.Id);
                entity.Property(f => f.Name).IsRequired().HasMaxLength(200);
                entity.Property(f => f.Description).HasMaxLength(500);
                entity.Property(f => f.IsLocked).HasDefaultValue(false);
            });

            // FilterCriteria table removed from schema - dynamic criteria support disabled.

            modelBuilder.Entity<UserGroup>(entity =>
            {
                entity.ToTable("UserGroups");
                entity.HasKey(ug => ug.Id);
                entity.HasOne(ug => ug.User).WithMany().HasForeignKey(ug => ug.UserId).OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(ug => ug.FilterGroup).WithMany(g => g.UserGroups).HasForeignKey(ug => ug.FilterGroupId).OnDelete(DeleteBehavior.Cascade);
            });
            // Map PDFs table
            modelBuilder.Entity<GIDataBackend.Models.GIDataPdf>(entity =>
            {
                entity.ToTable("tbl_GIData_PDFs");
                entity.HasKey(e => e.PdfDirectory);
                entity.Property(e => e.PdfDirectory).HasColumnName("PDF_Directory");
            });
            
            modelBuilder.Entity<GIDataBackend.Models.AuditEntry>(entity =>
            {
                entity.ToTable("AuditEntries");
                entity.HasKey(a => a.Id);
                entity.Property(a => a.Timestamp).HasColumnType("datetimeoffset");
                entity.Property(a => a.Username).HasMaxLength(256);
                entity.Property(a => a.FirstName).HasMaxLength(128);
                entity.Property(a => a.LastName).HasMaxLength(128);
                entity.Property(a => a.Action).IsRequired().HasMaxLength(100);
                entity.Property(a => a.Entity).HasMaxLength(100);
                entity.Property(a => a.EntityId).HasMaxLength(200);
                entity.Property(a => a.IpAddress).HasMaxLength(100);
                entity.Property(a => a.UserAgent).HasMaxLength(1024);
                entity.Property(a => a.Details).HasColumnType("nvarchar(max)");
            });
            // AccountRequests table removed - account-request handled via SMTP only
        }
    }
}