using GIDataBackend.Data;
using GIDataBackend.DTOs;
using GIDataBackend.Models;
using Microsoft.EntityFrameworkCore;

namespace GIDataBackend.Services
{
    public class UserService : IUserService
    {
        private readonly GIDataContext _db;
        public UserService(GIDataContext db) => _db = db;

        public async Task<IEnumerable<UserDto>> GetAllAsync()
        {
            return await _db.Users
                .OrderBy(u => u.Username)
                .Select(u => new UserDto(u.Id, u.Username, u.Email, u.Title, u.Notes, u.IsAdmin, u.CreatedAt, u.CreatedBy))
                .ToListAsync();
        }

        public async Task<UserDto?> GetByUsernameAsync(string username)
        {
            var u = await _db.Users.FirstOrDefaultAsync(x => x.Username == username);
            if (u == null) return null;
            return new UserDto(u.Id, u.Username, u.Email, u.Title, u.Notes, u.IsAdmin, u.CreatedAt, u.CreatedBy);
        }

        public async Task<UserDto> CreateAsync(UserCreateDto dto, string createdBy)
        {
            if (await _db.Users.AnyAsync(u => u.Username == dto.Username))
                throw new InvalidOperationException("Username already exists");

            var user = new User
            {
                Username = dto.Username,
                Email = dto.Email,
                Title = dto.Title,
                Notes = dto.Notes,
                IsAdmin = dto.IsAdmin,
                CreatedBy = createdBy
            };

            _db.Users.Add(user);
            await _db.SaveChangesAsync();

            return new UserDto(user.Id, user.Username, user.Email, user.Title, user.Notes, user.IsAdmin, user.CreatedAt, user.CreatedBy);
        }

        public async Task<bool> DeleteAsync(string username)
        {
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Username == username);
            if (user == null) return false;
            _db.Users.Remove(user);
            await _db.SaveChangesAsync();
            return true;
        }
    }
}