using AnujCRM.Data;
using AnujCRM.DTOs;
using AnujCRM.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace AnujCRM.Services
{
    public interface IAuthService
    {
        Task<AuthResponseDto?> LoginAsync(LoginDto dto);
        Task<AuthResponseDto> RegisterAsync(RegisterDto dto, int createdByUserId);
        Task<UserDto?> UpdateUserAsync(int id, UpdateUserDto dto, int updatedByUserId);
        Task<bool> DeleteUserAsync(int id, int deletedByUserId);
        Task<UserDto?> GetByIdAsync(int id);
        Task<List<UserDto>> GetAllUsersAsync(int pageSize = 100);
        Task<List<ContactDropdownDto>> GetContactsByUserAsync(int userId);
    }

    public class AuthService : IAuthService
    {
        private readonly AppDbContext _db;
        private readonly IConfiguration _config;

        public AuthService(AppDbContext db, IConfiguration config)
        {
            _db = db;
            _config = config;
        }

        // ─── LOGIN ─────────────────────────────────────────────────────────────
        public async Task<AuthResponseDto?> LoginAsync(LoginDto dto)
        {
            var user = await _db.Users
                .FirstOrDefaultAsync(u => u.Email == dto.Email);

            if (user == null) return null;

            if (!BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
                return null;

            if (!user.IsActive) return null;

            return new AuthResponseDto(GenerateToken(user),user.Name,user.Email,user.Role,user.Id);
        }

        // ─── REGISTER ──────────────────────────────────────────────────────────
        public async Task<AuthResponseDto> RegisterAsync(RegisterDto dto, int loggedInUserId)
        {
            var exists = await _db.Users.AnyAsync(u => u.Email == dto.Email);

            if (exists)
                throw new InvalidOperationException("Email already registered.");

            var loggedInUser = await _db.Users.FindAsync(loggedInUserId);

            if (loggedInUser == null)
                throw new Exception("Logged-in user not found");

            int createdById;

            if (loggedInUser.Role == "Admin" && dto.Role == "User")
            {
                if (!dto.CreatedBy.HasValue)
                    throw new Exception("SuperUser must be selected");

                createdById = dto.CreatedBy.Value;
            }
            else if (loggedInUser.Role == "Admin" && dto.Role == "SuperUser")
            {
                createdById = loggedInUserId;
            }
            else if (loggedInUser.Role == "SuperUser" && dto.Role == "User")
            {
                createdById = loggedInUserId;
            }
            else
            {
                createdById = loggedInUserId;
            }

            var user = new User
            {
                Name = dto.Name,
                Email = dto.Email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
                Role = dto.Role,
                Phone = dto.Phone,
                AlterPhone = dto.AlterPhone,
                Address = dto.Address,
                AlterAddress = dto.AlterAddress,
                City = dto.City,
                Department = dto.Department,
                CreatedAt = DateTime.UtcNow,
                IsActive = true,
                CreatedBy = createdById
            };

            _db.Users.Add(user);
            await _db.SaveChangesAsync();

            return new AuthResponseDto(GenerateToken(user),user.Name,user.Email,user.Role,user.Id);
        }

        // ─── UPDATE USER ───────────────────────────────────────────────────────
        public async Task<UserDto?> UpdateUserAsync(int id,UpdateUserDto dto,int updatedByUserId)
        {
            var user = await _db.Users.FirstOrDefaultAsync(x => x.Id == id);

            if (user == null) return null;

            user.Name = dto.Name;
            user.Email = dto.Email;
            user.Phone = dto.Phone;
            user.AlterPhone = dto.AlterPhone;
            user.Address = dto.Address;
            user.AlterAddress = dto.AlterAddress;
            user.City = dto.City;
            user.Department = dto.Department;

            user.UpdatedAt = DateTime.UtcNow;
            user.UpdatedBy = updatedByUserId;

            await _db.SaveChangesAsync();

            return await GetByIdAsync(user.Id);
        }

        // ─── DELETE USER (soft delete) ─────────────────────────────────────────
        public async Task<bool> DeleteUserAsync(int id, int deletedByUserId)
        {
            var user = await _db.Users.FirstOrDefaultAsync(x => x.Id == id);
            if (user == null) return false;

            _db.Users.Remove(user); 
            await _db.SaveChangesAsync();
            return true;
        }

        // ─── GET BY ID ─────────────────────────────────────────────────────────
        public async Task<UserDto?> GetByIdAsync(int id)
        {
            return await _db.Users
                .Where(u => u.Id == id)
                .Select(u => new UserDto(u.Id,u.Name,u.Email,u.Role,u.CreatedAt,u.Phone,u.AlterPhone,u.Address,u.AlterAddress, u.City,u.IsActive,u.Department,u.UpdatedAt,u.CreatedBy,u.UpdatedBy))
                .FirstOrDefaultAsync();
        }

        // ─── GET ALL USERS ─────────────────────────────────────────────────────
        public async Task<List<UserDto>> GetAllUsersAsync(int pageSize = 100)
        {
            return await _db.Users
                .Where(u => u.IsActive)
                .Select(u => new UserDto(u.Id,u.Name,u.Email,u.Role,u.CreatedAt,u.Phone,u.AlterPhone,u.Address,u.AlterAddress, u.City,u.IsActive,u.Department,u.UpdatedAt,u.CreatedBy,u.UpdatedBy))
                .Take(pageSize)
                .ToListAsync();
        }

        // ─── CONTACT DROPDOWN ──────────────────────────────────────────────────
        public async Task<List<ContactDropdownDto>> GetContactsByUserAsync(int userId)
        {
            return await _db.Contacts
                .Where(c => c.CreatedBy == userId && c.Status == "Active")
                .Select(c => new ContactDropdownDto(c.Id, c.Name, c.Email, c.Phone))
                .ToListAsync();
        }

        // ─── JWT TOKEN ─────────────────────────────────────────────────────────
        private string GenerateToken(User user)
        {
            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(_config["Jwt:Key"]!)
            );

            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Email,          user.Email),
                new Claim(ClaimTypes.Name,           user.Name),
                new Claim(ClaimTypes.Role,           user.Role),
            };

            var token = new JwtSecurityToken(
                issuer: _config["Jwt:Issuer"],
                audience: _config["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddDays(7),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}