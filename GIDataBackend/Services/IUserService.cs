using GIDataBackend.DTOs;

namespace GIDataBackend.Services
{
    public interface IUserService
    {
        Task<IEnumerable<UserDto>> GetAllAsync();
    Task<UserDto?> GetByUsernameAsync(string username);
        Task<UserDto> CreateAsync(UserCreateDto dto, string createdBy);
        Task<bool> DeleteAsync(string username);
    }
}