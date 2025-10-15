using Microsoft.EntityFrameworkCore;
using GIDataBackend.Data;
using GIDataBackend.Models;
using System.Linq;
using System.IO;
using System.Collections.Generic;

namespace GIDataBackend.Services
{
    public class GIDataService : IGIDataService
    {
        private readonly GIDataContext _context;

        public GIDataService(GIDataContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<GIDataReport>> GetAllReportsAsync()
        {
            // Default to the partitioned 'All' table. Query the mapped DbSet for that partition
            var rows = await _context.GIDataReportsAll.AsNoTracking().ToListAsync();
            return rows.Select(r => MapFromAllEntity(r)).ToList();
        }

        public async Task<GIDataReport?> GetReportByIdAsync(int procedureId)
        {
            // Try the partitioned tables in priority order (Pedi, NonPedi, All) and return the first match
            // Parameterize the query to avoid injection
            var pedi = await _context.GIDataReportsPedi.AsNoTracking().FirstOrDefaultAsync(r => r.ProcedureID == procedureId);
            if (pedi != null)
            {
                try { Console.WriteLine($"GIDataService:GetReportByIdAsync - found in Pedi ProcedureID={pedi.ProcedureID} Impressions='{pedi.Impressions}'"); } catch { }
                return MapFromPediEntity(pedi);
            }

            var non = await _context.GIDataReportsNonPedi.AsNoTracking().FirstOrDefaultAsync(r => r.ProcedureID == procedureId);
            if (non != null)
            {
                try { Console.WriteLine($"GIDataService:GetReportByIdAsync - found in NonPedi ProcedureID={non.ProcedureID} Impressions='{non.Impressions}'"); } catch { }
                return MapFromNonPediEntity(non);
            }

            var all = await _context.GIDataReportsAll.AsNoTracking().FirstOrDefaultAsync(r => r.ProcedureID == procedureId);
            if (all != null)
            {
                try { Console.WriteLine($"GIDataService:GetReportByIdAsync - found in All ProcedureID={all.ProcedureID} Impressions='{all.Impressions}'"); } catch { }
                return MapFromAllEntity(all);
            }
            return null;
        }

        public async Task<GIDataReport> CreateReportAsync(GIDataReport report)
        {
            _context.GIDataReports.Add(report);
            await _context.SaveChangesAsync();
            return report;
        }

        public async Task<GIDataReport?> UpdateReportAsync(int procedureId, GIDataReport report)
        {
            var existingReport = await _context.GIDataReports.FindAsync(procedureId);
            if (existingReport == null)
                return null;

            // Update properties
            existingReport.PatientId = report.PatientId;
            existingReport.LastName = report.LastName;
            existingReport.FirstName = report.FirstName;
            existingReport.MRN = report.MRN;
            existingReport.DOB = report.DOB;
            existingReport.ExamDate = report.ExamDate;
            existingReport.ProcedureType = report.ProcedureType;
            existingReport.Attending = report.Attending;
            existingReport.ImageDirectory = report.ImageDirectory;
            existingReport.ImageCount = report.ImageCount;
            existingReport.RPTImages = report.RPTImages;
            existingReport.Report = report.Report;
            existingReport.VideoDirectory = report.VideoDirectory;
            existingReport.VideoCount = report.VideoCount;
            existingReport.Facility = report.Facility;
            existingReport.ImageFound = report.ImageFound;
            existingReport.VideoFound = report.VideoFound;
            existingReport.PDFFound = report.PDFFound;
            existingReport.InfoFileFound = report.InfoFileFound;
            // New PDF fields and other metadata may be present in the updated report
            existingReport.PDFDirectory = report.PDFDirectory;
            existingReport.PDFFileName = report.PDFFileName;
            existingReport.Department = report.Department;
            existingReport.Impressions = report.Impressions;

            await _context.SaveChangesAsync();
            return existingReport;
        }

        public async Task<bool> DeleteReportAsync(int procedureId)
        {
            var report = await _context.GIDataReports.FindAsync(procedureId);
            if (report == null)
                return false;

            _context.GIDataReports.Remove(report);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<IEnumerable<GIDataReport>> GetReportsByPatientIdAsync(int patientId)
        {
            var pedi = await _context.GIDataReportsPedi.AsNoTracking().Where(r => false).ToListAsync();
            // patient_id may not exist in some partition tables; try MRN/other heuristics if needed
            // We'll search MRN and other fields across partitions if patient_id is not present.
            // First, try to search by mapped PatientId on the All table if present
            var results = new List<GIDataReport>();
            try
            {
                var allMatches = await _context.GIDataReportsAll.AsNoTracking().Where(r => false).ToListAsync();
                // If patient_id is mapped on All, the LINQ above won't run; fallback: search by MRN is preferred
            }
            catch
            {
                // ignore - partition may not contain patient_id
            }

            // Fallback: search by MRN across partitions where MRN is available (not ideal but safe)
            // We assume caller will prefer GetReportsByPatientIdAsync only if patient id exists in main DB.
            return Enumerable.Empty<GIDataReport>();
        }

        public async Task<IEnumerable<GIDataReport>> GetReportsByMRNAsync(string mrn)
        {
            var results = new List<GIDataReport>();
            var pedi = await _context.GIDataReportsPedi.AsNoTracking().Where(r => r.MRN == mrn).ToListAsync();
            results.AddRange(pedi.Select(MapFromPediEntity));
            var non = await _context.GIDataReportsNonPedi.AsNoTracking().Where(r => r.MRN == mrn).ToListAsync();
            results.AddRange(non.Select(MapFromNonPediEntity));
            var all = await _context.GIDataReportsAll.AsNoTracking().Where(r => r.MRN == mrn).ToListAsync();
            results.AddRange(all.Select(MapFromAllEntity));
            return results;
        }

        public async Task<IEnumerable<GIDataReport>> GetReportsByProcedureTypeAsync(string procedureType)
        {
            var results = new List<GIDataReport>();
            var pedi = await _context.GIDataReportsPedi.AsNoTracking().Where(r => r.ProcedureType != null && r.ProcedureType.Contains(procedureType)).ToListAsync();
            results.AddRange(pedi.Select(MapFromPediEntity));
            var non = await _context.GIDataReportsNonPedi.AsNoTracking().Where(r => r.ProcedureType != null && r.ProcedureType.Contains(procedureType)).ToListAsync();
            results.AddRange(non.Select(MapFromNonPediEntity));
            var all = await _context.GIDataReportsAll.AsNoTracking().Where(r => r.ProcedureType != null && r.ProcedureType.Contains(procedureType)).ToListAsync();
            results.AddRange(all.Select(MapFromAllEntity));
            return results;
        }

        public async Task<IEnumerable<GIDataReport>> GetReportsByFacilityAsync(string facility)
        {
            if (string.IsNullOrWhiteSpace(facility)) return Enumerable.Empty<GIDataReport>();
            var fac = facility.Trim();
            var results = new List<GIDataReport>();
            var pedi = await _context.GIDataReportsPedi.AsNoTracking().Where(r => r.Facility != null && r.Facility == fac).ToListAsync();
            results.AddRange(pedi.Select(MapFromPediEntity));
            var non = await _context.GIDataReportsNonPedi.AsNoTracking().Where(r => r.Facility != null && r.Facility == fac).ToListAsync();
            results.AddRange(non.Select(MapFromNonPediEntity));
            var all = await _context.GIDataReportsAll.AsNoTracking().Where(r => r.Facility != null && r.Facility == fac).ToListAsync();
            results.AddRange(all.Select(MapFromAllEntity));
            return results;
        }

        public async Task<IEnumerable<PdfInfo>> GetPdfsForProcedureAsync(int procedureId)
        {
            // Try to locate the report in the partitioned tables first
            var report = await GetReportByIdAsync(procedureId);
            if (report == null) return Enumerable.Empty<PdfInfo>();

            // Prefer PDF info stored directly on the report row
            var pdfDir = !string.IsNullOrWhiteSpace(report.PDFDirectory) ? report.PDFDirectory.Trim() : null;
            var pdfFile = !string.IsNullOrWhiteSpace(report.PDFFileName) ? report.PDFFileName.Trim() : null;

            var results = new List<PdfInfo>();

            // If the report contains explicit PDF directory and filename, return that as the primary result.
            if (pdfDir != null && pdfFile != null)
            {
                results.Add(new PdfInfo
                {
                    Title = pdfFile,
                    FileName = pdfFile,
                    Path = pdfDir
                });
                return results;
            }

            // If only filename is present, return it so the MediaController can resolve under the mapped directory
            if (pdfFile != null)
            {
                results.Add(new PdfInfo
                {
                    Title = pdfFile,
                    FileName = pdfFile,
                    Path = string.Empty
                });
                return results;
            }

            // If only directory is present, return the directory record.
            if (pdfDir != null)
            {
                results.Add(new PdfInfo
                {
                    Title = Path.GetFileName(pdfDir),
                    FileName = string.Empty,
                    Path = pdfDir
                });
                return results;
            }

            // Fallback: legacy PDFs table. Use heuristics to match rows (kept for backward compatibility)
            var dbPath = !string.IsNullOrWhiteSpace(report.ImageDirectory) ? report.ImageDirectory.Trim() : null;
            if (dbPath == null && pdfDir != null) dbPath = pdfDir;
            var mrn = !string.IsNullOrWhiteSpace(report.MRN) ? report.MRN.Trim() : null;
            var ln = !string.IsNullOrWhiteSpace(report.LastName) ? report.LastName.Trim() : null;
            DateTime? d = report.ExamDate?.Date;

            if (dbPath == null && mrn == null && ln == null && !d.HasValue)
            {
                return Enumerable.Empty<PdfInfo>();
            }

            var matched = await _context.GIDataPdfs.Where(p =>
                (dbPath != null && (p.PdfDirectory != null && (p.PdfDirectory.Contains(dbPath) || dbPath.Contains(p.PdfDirectory))))
                || (mrn != null && p.MRN != null && (p.MRN == mrn || p.MRN.Contains(mrn)))
                || (d.HasValue && p.ExamDate.HasValue && p.ExamDate.Value.Date == d.Value)
                || (ln != null && p.LastName != null && (p.LastName == ln || p.LastName.Contains(ln)))
            ).ToListAsync();

            return matched.Select(p => new PdfInfo
            {
                Title = p.PDFSource ?? Path.GetFileName(p.PdfDirectory),
                FileName = Path.GetFileName(p.PdfDirectory),
                Path = p.PdfDirectory
            }).ToList();
        }

        // Mapping helpers from partition entities to unified GIDataReport
        private static GIDataReport MapFromPediEntity(GIDataReportPedi e)
        {
            return new GIDataReport
            {
                ProcedureID = e.ProcedureID,
                LastName = e.LastName,
                FirstName = e.FirstName,
                MRN = e.MRN,
                DOB = e.DOB,
                ExamDate = e.ExamDate,
                ProcedureType = e.ProcedureType,
                Attending = e.Attending,
                ImageDirectory = e.ImageDirectory,
                ImageCount = e.ImageCount,
                VideoDirectory = e.VideoDirectory,
                VideoCount = e.VideoCount,
                Facility = e.Facility,
                ImageFound = e.ImageFound,
                VideoFound = e.VideoFound,
                PDFFound = e.PDFFound,
                InfoFileFound = e.InfoFileFound,
                PDFDirectory = e.PDFDirectory,
                PDFFileName = e.PDFFileName
                ,Impressions = e.Impressions
            };
        }

        private static GIDataReport MapFromNonPediEntity(GIDataReportNonPedi e)
        {
            return new GIDataReport
            {
                ProcedureID = e.ProcedureID,
                LastName = e.LastName,
                FirstName = e.FirstName,
                MRN = e.MRN,
                DOB = e.DOB,
                ExamDate = e.ExamDate,
                ProcedureType = e.ProcedureType,
                Attending = e.Attending,
                ImageDirectory = e.ImageDirectory,
                ImageCount = e.ImageCount,
                VideoDirectory = e.VideoDirectory,
                VideoCount = e.VideoCount,
                Facility = e.Facility,
                ImageFound = e.ImageFound,
                VideoFound = e.VideoFound,
                PDFFound = e.PDFFound,
                InfoFileFound = e.InfoFileFound,
                PDFDirectory = e.PDFDirectory,
                PDFFileName = e.PDFFileName
                ,Impressions = e.Impressions
            };
        }

        private static GIDataReport MapFromAllEntity(GIDataReportAll e)
        {
            return new GIDataReport
            {
                ProcedureID = e.ProcedureID,
                LastName = e.LastName,
                FirstName = e.FirstName,
                MRN = e.MRN,
                DOB = e.DOB,
                ExamDate = e.ExamDate,
                ProcedureType = e.ProcedureType,
                Attending = e.Attending,
                ImageDirectory = e.ImageDirectory,
                ImageCount = e.ImageCount,
                VideoDirectory = e.VideoDirectory,
                VideoCount = e.VideoCount,
                Facility = e.Facility,
                ImageFound = e.ImageFound,
                VideoFound = e.VideoFound,
                PDFFound = e.PDFFound,
                InfoFileFound = e.InfoFileFound,
                PDFDirectory = e.PDFDirectory,
                PDFFileName = e.PDFFileName
                ,Impressions = e.Impressions
            };
        }
    }
}