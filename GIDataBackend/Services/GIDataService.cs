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
            return await _context.GIDataReports
                .Where(r => r.Facility == facility)
                .ToListAsync();
        }

        public async Task<IEnumerable<PdfInfo>> GetPdfsForProcedureAsync(int procedureId)
        {
            var report = await _context.GIDataReports.FindAsync(procedureId);
            if (report == null) return Enumerable.Empty<PdfInfo>();

            // Build EF-compatible OR-style where clause combining heuristics
            var dbPath = !string.IsNullOrWhiteSpace(report.ImageDirectory) ? report.ImageDirectory.Trim() : null;
            var mrn = !string.IsNullOrWhiteSpace(report.MRN) ? report.MRN.Trim() : null;
            var ln = !string.IsNullOrWhiteSpace(report.LastName) ? report.LastName.Trim() : null;
            DateTime? d = report.ExamDate?.Date;

            // If no heuristics available, return empty
            if (dbPath == null && mrn == null && ln == null && !d.HasValue)
            {
                return Enumerable.Empty<PdfInfo>();
            }

            var matched = await _context.GIDataPdfs.Where(p =>
                (dbPath != null && (p.PdfDirectory.Contains(dbPath) || dbPath.Contains(p.PdfDirectory)))
                || (mrn != null && p.MRN != null && (p.MRN == mrn || p.MRN.Contains(mrn)))
                || (d.HasValue && p.ExamDate.HasValue && p.ExamDate.Value.Date == d.Value)
                || (ln != null && p.LastName != null && (p.LastName == ln || p.LastName.Contains(ln)))
            ).ToListAsync();

            var results = matched.Select(p => new PdfInfo
            {
                Title = p.PDFSource ?? Path.GetFileName(p.PdfDirectory),
                FileName = Path.GetFileName(p.PdfDirectory),
                Path = p.PdfDirectory
            }).ToList();

            return results;
        }
    }
}