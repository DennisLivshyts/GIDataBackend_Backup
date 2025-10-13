using System.Threading.Tasks;
using GIDataBackend.Models;

namespace GIDataBackend.Services
{
    public interface IAuditService
    {
        Task RecordAsync(AuditEntry entry);
    }
}
