using GIDataBackend.DTOs;

namespace GIDataBackend.Services
{
    public interface IUserService
    {
        Task<IEnumerable<UserDto>> GetAllAsync();
    Task<UserDto?> GetByUsernameAsync(string username);
        Task<UserDto> CreateAsync(UserCreateDto dto, string createdBy);
        Task<UserDto> UpdateAsync(string username, UserCreateDto dto, string updatedBy);
        Task<bool> DeleteAsync(string username);
    }
}