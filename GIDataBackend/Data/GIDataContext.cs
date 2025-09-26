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
        public DbSet<User> Users { get; set; }
    public DbSet<GIDataBackend.Models.GIDataPdf> GIDataPdfs { get; set; }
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

                // Configure string columns with max length for nvarchar(max) fields
                entity.Property(e => e.RPTImages)
                    .HasColumnType("nvarchar(max)");

                entity.Property(e => e.Report)
                    .HasColumnType("nvarchar(max)");

                entity.Property(e => e.InfoFileFound)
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
                entity.Property(u => u.IsAdmin).HasDefaultValue(false);
            });
            // Map PDFs table
            modelBuilder.Entity<GIDataBackend.Models.GIDataPdf>(entity =>
            {
                entity.ToTable("tbl_GIData_PDFs");
                entity.HasKey(e => e.PdfDirectory);
                entity.Property(e => e.PdfDirectory).HasColumnName("PDF_Directory");
            });
            
        }
    }
}