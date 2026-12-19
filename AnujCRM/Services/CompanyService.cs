using Microsoft.EntityFrameworkCore;
using AnujCRM.Data;
using AnujCRM.DTOs;
using AnujCRM.Models;

namespace AnujCRM.Services
{
    public interface ICompanyService
    {
        Task<PagedResult<CompanyDto>> GetAllAsync(int userId, string role, string? search, int page, int pageSize);
        Task<CompanyDto?> GetByIdAsync(int id);
        Task<CompanyDto> CreateAsync(CreateCompanyDto dto);
        Task<CompanyDto?> UpdateAsync(int id, CreateCompanyDto dto, int userId);
        Task<bool> DeleteAsync(int id, int userId, string role);
    }

    public class CompanyService : ICompanyService
    {
        private readonly AppDbContext _db;

        public CompanyService(AppDbContext db)
        {
            _db = db;
        }

        // ─── GET ALL WITH ROLE FILTER ─────────────────────────
        public async Task<PagedResult<CompanyDto>> GetAllAsync(int userId,string role,string? search,int page,int pageSize)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 10;

            var q = _db.Companies
                .Include(c => c.Contacts)
                .AsQueryable();

            if (role == "Admin")
            {
                // full access
            }
            else if (role == "SuperUser")
            {
                var allowedUserIds = await _db.Users
                    .Where(u => u.Id == userId || u.CreatedBy == userId)
                    .Select(u => u.Id)
                    .ToListAsync();

                q = q.Where(c => c.CreatedBy.HasValue && allowedUserIds.Contains(c.CreatedBy.Value));
            }
            else 
            {
                q = q.Where(c => c.CreatedBy == userId);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.ToLower();

                q = q.Where(c =>
                    (c.Name != null && c.Name.ToLower().Contains(search)) ||
                    (c.Industry != null && c.Industry.ToLower().Contains(search)));
            }

            var total = await q.CountAsync();

            var items = await q
                .OrderBy(c => c.Name)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(c => new CompanyDto(
                    c.Id,
                    c.Name ?? "",
                    c.Industry ?? "",
                    c.Website ?? "", 
                    c.Email ?? "",
                    c.Phone ?? "",
                    c.GSTNumber ?? "",
                    c.Employees,
                    c.Status ?? "Active",
                    c.CreatedAt,
                    c.Contacts.Count(),
                    c.ManagerName,
                    c.ManagerPhone,
                    c.Address,
                    c.City,
                    c.State,
                    c.Pincode,
                    c.AnnualRevenue,
                    c.Description
                ))
                .ToListAsync();

            return new PagedResult<CompanyDto>(items,total,page,pageSize,(int)Math.Ceiling(total / (double)pageSize)
            );
        }

        // ─── GET BY ID ───────────────────────────────────────
        public async Task<CompanyDto?> GetByIdAsync(int id)
        {
            var c = await _db.Companies
                .Include(x => x.Contacts)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (c == null) return null;

            return new CompanyDto(
                c.Id,
                c.Name ?? "",
                c.Industry ?? "",
                c.Website ?? "", 
                c.Email ?? "",
                c.Phone ?? "",
                c.GSTNumber ?? "",
                c.Employees,
                c.Status ?? "Active",
                c.CreatedAt,
                c.Contacts.Count,
                c.ManagerName,
                c.ManagerPhone,
                c.Address,
                c.City,
                c.State,
                c.Pincode,
                c.AnnualRevenue,
                c.Description
            );
        }

        // ─── CREATE ─────────────────────────────────────────
        public async Task<CompanyDto> CreateAsync(CreateCompanyDto dto)
        {
            var c = new Company
            {
                Name = dto.Name,
                Industry = dto.Industry,
                Website = dto.Website, 
                Email = dto.Email,
                Phone = dto.Phone,
                GSTNumber = dto.GSTNumber,
                Employees = dto.Employees,
                Status = dto.Status ?? "Active",
                ManagerName = dto.ManagerName,
                ManagerPhone = dto.ManagerPhone,
                Address = dto.Address,
                City = dto.City,
                State = dto.State,
                Pincode = dto.Pincode,
                AnnualRevenue = dto.AnnualRevenue,
                Description = dto.Description,
                CreatedBy = dto.CreatedBy,
                CreatedAt = DateTime.UtcNow
            };

            _db.Companies.Add(c);
            await _db.SaveChangesAsync();

            return await GetByIdAsync(c.Id) ?? throw new Exception("Error creating company");
        }

        // ─── UPDATE WITH ROLE CHECK ─────────────────────────
        public async Task<CompanyDto?> UpdateAsync(int id, CreateCompanyDto dto, int userId)
        {
            var c = await _db.Companies.FirstOrDefaultAsync(x => x.Id == id);
            if (c == null) return null;

            var user = await _db.Users.FirstOrDefaultAsync(x => x.Id == userId);
            if (user == null) return null;

            bool canEdit = false;

            if (user.Role == "Admin")
            {
                canEdit = true;
            }
            else if (user.Role == "SuperUser")
            {
                var allowedUserIds = await _db.Users
                    .Where(u => u.Id == userId || u.CreatedBy == userId)
                    .Select(u => u.Id)
                    .ToListAsync();

                canEdit = c.CreatedBy.HasValue && allowedUserIds.Contains(c.CreatedBy.Value);
            }
            else
            {
                canEdit = c.CreatedBy == userId;
            }

            if (!canEdit)
                throw new UnauthorizedAccessException();

            c.Name = dto.Name;
            c.Industry = dto.Industry;
            c.Website = dto.Website; 
            c.Email = dto.Email;
            c.Phone = dto.Phone;
            c.GSTNumber = dto.GSTNumber;
            c.Employees = dto.Employees;
            c.Status = dto.Status ?? "Active";
            c.ManagerName = dto.ManagerName;
            c.ManagerPhone = dto.ManagerPhone;
            c.Address = dto.Address;
            c.City = dto.City;
            c.State = dto.State;
            c.Pincode = dto.Pincode;
            c.AnnualRevenue = dto.AnnualRevenue;
            c.Description = dto.Description;
            c.UpdatedAt = DateTime.UtcNow;
            c.UpdatedBy = userId;

            await _db.SaveChangesAsync();

            return await GetByIdAsync(c.Id);
        }

        // ─── DELETE WITH ROLE CHECK ─────────────────────────
        public async Task<bool> DeleteAsync(int id, int userId, string role)
        {
            var c = await _db.Companies.FirstOrDefaultAsync(x => x.Id == id);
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

                canDelete = c.CreatedBy.HasValue && allowedUserIds.Contains(c.CreatedBy.Value);
            }
            else
            {
                canDelete = c.CreatedBy == userId;
            }

            if (!canDelete)
                throw new UnauthorizedAccessException();

            _db.Companies.Remove(c);
            await _db.SaveChangesAsync();

            return true;
        }
    }
}