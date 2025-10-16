using GIDataBackend.DTOs;

namespace GIDataBackend.Services
{
    public interface IAccountRequestService
    {
        Task SendRequestAsync(AccountRequestDto dto);
    }
}
