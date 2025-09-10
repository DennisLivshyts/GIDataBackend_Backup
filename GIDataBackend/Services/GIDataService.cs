using Microsoft.EntityFrameworkCore;
using GIDataBackend.Data;
using GIDataBackend.Models;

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
    }
}