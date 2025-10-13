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
                .Select(u => new UserDto(u.Id, u.Username, u.FirstName, u.LastName, u.Email, u.Title, u.Notes, u.IsAdmin, u.CreatedAt, u.CreatedBy))
                .ToListAsync();
        }

        public async Task<UserDto?> GetByUsernameAsync(string username)
        {
            var u = await _db.Users.FirstOrDefaultAsync(x => x.Username == username);
            if (u == null) return null;
            return new UserDto(u.Id, u.Username, u.FirstName, u.LastName, u.Email, u.Title, u.Notes, u.IsAdmin, u.CreatedAt, u.CreatedBy);
        }

        public async Task<UserDto> CreateAsync(UserCreateDto dto, string createdBy)
        {
            if (await _db.Users.AnyAsync(u => u.Username == dto.Username))
                throw new InvalidOperationException("Username already exists");

            var user = new User
            {
                Username = dto.Username,
                FirstName = dto.FirstName,
                LastName = dto.LastName,
                Email = dto.Email,
                Title = dto.Title,
                Notes = dto.Notes,
                IsAdmin = dto.IsAdmin,
                CreatedBy = createdBy
            };

            _db.Users.Add(user);
            await _db.SaveChangesAsync();

            return new UserDto(user.Id, user.Username, user.FirstName, user.LastName, user.Email, user.Title, user.Notes, user.IsAdmin, user.CreatedAt, user.CreatedBy);
        }

        public async Task<bool> DeleteAsync(string username)
        {
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Username == username);
            if (user == null) return false;
            _db.Users.Remove(user);
            await _db.SaveChangesAsync();
            return true;
        }

        public async Task<UserDto> UpdateAsync(string username, UserCreateDto dto, string updatedBy)
        {
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Username == username);
            if (user == null) throw new KeyNotFoundException("User not found");

            // If username is changing, ensure new username isn't already taken by another user
            if (!string.Equals(username, dto.Username, StringComparison.OrdinalIgnoreCase))
            {
                if (await _db.Users.AnyAsync(u => u.Username == dto.Username))
                    throw new InvalidOperationException("Username already exists");
            }

            // Update fields in-place (preserve Id, CreatedAt, CreatedBy)
            user.Username = dto.Username;
            user.FirstName = dto.FirstName;
            user.LastName = dto.LastName;
            user.Email = dto.Email;
            user.Title = dto.Title;
            user.Notes = dto.Notes;
            user.IsAdmin = dto.IsAdmin;

            // Optionally track who last updated; for now set CreatedBy if not present (or keep CreatedBy unchanged)
            await _db.SaveChangesAsync();

            return new UserDto(user.Id, user.Username, user.FirstName, user.LastName, user.Email, user.Title, user.Notes, user.IsAdmin, user.CreatedAt, user.CreatedBy);
        }
    }
}