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
            return await _context.GIDataReports.ToListAsync();
        }

        public async Task<GIDataReport?> GetReportByIdAsync(int procedureId)
        {
            return await _context.GIDataReports.FindAsync(procedureId);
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
            return await _context.GIDataReports
                .Where(r => r.PatientId == patientId)
                .ToListAsync();
        }

        public async Task<IEnumerable<GIDataReport>> GetReportsByMRNAsync(string mrn)
        {
            return await _context.GIDataReports
                .Where(r => r.MRN == mrn)
                .ToListAsync();
        }

        public async Task<IEnumerable<GIDataReport>> GetReportsByProcedureTypeAsync(string procedureType)
        {
            return await _context.GIDataReports
                .Where(r => r.ProcedureType != null && r.ProcedureType.Contains(procedureType))
                .ToListAsync();
        }

        public async Task<IEnumerable<GIDataReport>> GetReportsByFacilityAsync(string facility)
        {
            if (string.IsNullOrWhiteSpace(facility)) return Enumerable.Empty<GIDataReport>();
            var fac = facility.Trim();
            return await _context.GIDataReports
                .Where(r => r.Facility != null && r.Facility == fac)
                .ToListAsync();
        }

        public async Task<IEnumerable<PdfInfo>> GetPdfsForProcedureAsync(int procedureId)
        {
            var report = await _context.GIDataReports.FindAsync(procedureId);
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
    }
}