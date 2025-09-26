using GIDataBackend.Models;

namespace GIDataBackend.Services
{
    public interface IGIDataService
    {
        Task<IEnumerable<GIDataReport>> GetAllReportsAsync();
        Task<GIDataReport?> GetReportByIdAsync(int procedureId);
        Task<GIDataReport> CreateReportAsync(GIDataReport report);
        Task<GIDataReport?> UpdateReportAsync(int procedureId, GIDataReport report);
        Task<bool> DeleteReportAsync(int procedureId);
        Task<IEnumerable<GIDataReport>> GetReportsByPatientIdAsync(int patientId);
        Task<IEnumerable<GIDataReport>> GetReportsByMRNAsync(string mrn);
        Task<IEnumerable<GIDataReport>> GetReportsByProcedureTypeAsync(string procedureType);
        Task<IEnumerable<GIDataReport>> GetReportsByFacilityAsync(string facility);
        // Fetch PDF metadata rows related to a specific procedure/report (if available)
        Task<IEnumerable<PdfInfo>> GetPdfsForProcedureAsync(int procedureId);
    }
}
