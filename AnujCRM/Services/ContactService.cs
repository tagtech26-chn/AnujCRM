using AnujCRM.Data;
using AnujCRM.DTOs;
using AnujCRM.Models;
using Microsoft.EntityFrameworkCore;

namespace AnujCRM.Services
{
    public interface IContactService
    {
        Task<PagedResult<ContactDto>> GetAllAsync(int userId, string role, string? search, string? status, int page, int pageSize);
        Task<ContactDto?> GetByIdAsync(int id);
        Task<ContactDto> CreateAsync(CreateContactDto dto, int userId);
        Task<ContactDto?> UpdateAsync(int id, CreateContactDto dto, int userId, string role);
        Task<bool> DeleteAsync(int id, int userId, string role);
    }

    public class ContactService : IContactService
    {
        private readonly AppDbContext _db;
        public ContactService(AppDbContext db) => _db = db;

        private static ContactDto Map(Contact c) =>
            new(
                c.Id, c.Name, c.Email, c.Phone, c.CompanyId,
                c.Company != null ? c.Company.Name : null,
                c.Status, c.CreatedAt, c.Position, c.Department,
                c.DOB, c.Address, c.City, c.State, c.Pincode, c.UpdatedAt
            );

        public async Task<PagedResult<ContactDto>> GetAllAsync(
            int userId,
            string role,
            string? search,
            string? status,
            int page,
            int pageSize)
        {
            var q = _db.Contacts
                .Include(c => c.Company)
                .AsQueryable();

            if (role == "Admin")
            {
            }
            else if (role == "SuperUser")
            {
                var userIds = await _db.Users
                    .Where(u => u.Id == userId || u.CreatedBy == userId)
                    .Select(u => u.Id)
                    .ToListAsync();

                q = q.Where(c => c.CreatedBy != null && userIds.Contains(c.CreatedBy.Value));
            }
            else 
            {
                q = q.Where(c => c.CreatedBy == userId);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.ToLower();
                q = q.Where(c =>
                    c.Name.ToLower().Contains(s) ||
                    c.Email.ToLower().Contains(s)
                );
            }

            if (!string.IsNullOrWhiteSpace(status) && status.ToLower() != "all")
            {
                var st = status.ToLower();
                q = q.Where(c => c.Status.ToLower() == st);
            }

            var total = await q.CountAsync();

            var items = await q
                .OrderByDescending(c => c.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new PagedResult<ContactDto>(items.Select(Map).ToList(),total,page,pageSize,(int)Math.Ceiling(total / (double)pageSize)
            );
        }

        public async Task<ContactDto?> GetByIdAsync(int id)
        {
            var c = await _db.Contacts
                .Include(x => x.Company)
                .FirstOrDefaultAsync(x => x.Id == id);

            return c == null ? null : Map(c);
        }

        public async Task<ContactDto> CreateAsync(CreateContactDto dto, int userId)
        {
            var c = new Contact
            {
                Name = dto.Name,
                Email = dto.Email,
                Phone = dto.Phone,
                CompanyId = dto.CompanyId,
                Status = dto.Status,
                Position = dto.Position,
                Department = dto.Department,
                DOB = dto.DOB,
                Address = dto.Address,
                City = dto.City,
                State = dto.State,
                Pincode = dto.Pincode,
                CreatedBy = userId,
                CreatedAt = DateTime.UtcNow
            };

            _db.Contacts.Add(c);
            await _db.SaveChangesAsync();

            return await GetByIdAsync(c.Id)
                   ?? throw new Exception("Error creating contact");
        }

        public async Task<ContactDto?> UpdateAsync(int id, CreateContactDto dto, int userId, string role)
        {
            var c = await _db.Contacts.FirstOrDefaultAsync(x => x.Id == id);
            if (c == null) return null;

            bool canEdit = false;

            if (role == "Admin")
            {
                canEdit = true;
            }
            else if (role == "SuperUser")
            {
                var allowedUserIds = await _db.Users
                    .Where(u => u.Id == userId || u.CreatedBy == userId)
                    .Select(u => u.Id)
                    .ToListAsync();

                canEdit = c.CreatedBy != null && allowedUserIds.Contains(c.CreatedBy.Value);
            }
            else
            {
                canEdit = c.CreatedBy == userId;
            }

            if (!canEdit)
                throw new UnauthorizedAccessException();

            c.Name = dto.Name;
            c.Email = dto.Email;
            c.Phone = dto.Phone;
            c.CompanyId = dto.CompanyId;
            c.Status = dto.Status;
            c.Position = dto.Position;
            c.Department = dto.Department;
            c.DOB = dto.DOB;
            c.Address = dto.Address;
            c.City = dto.City;
            c.State = dto.State;
            c.Pincode = dto.Pincode;
            c.UpdatedBy = userId;
            c.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();

            return await GetByIdAsync(c.Id);
        }

        public async Task<bool> DeleteAsync(int id, int userId, string role)
        {
            var c = await _db.Contacts.FirstOrDefaultAsync(x => x.Id == id);
            if (c == null) return false;

            bool canDelete = false;

            if (role == "Admin")
            {
                canDelete = true;
            }
            else if (role == "SuperUser")
            {
                var allowedUserIds = await _db.Users
                    .Where(u => u.Id == userId || u.CreatedBy == userId)
                    .Select(u => u.Id)
                    .ToListAsync();

                canDelete = c.CreatedBy != null && allowedUserIds.Contains(c.CreatedBy.Value);
            }
            else
            {
                canDelete = c.CreatedBy == userId;
            }

            if (!canDelete)
                throw new UnauthorizedAccessException();

            _db.Contacts.Remove(c);
            await _db.SaveChangesAsync();

            return true;
        }
    }
}