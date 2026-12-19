//using Microsoft.EntityFrameworkCore;
//using AnujCRM.Data;
//using AnujCRM.DTOs;
//using AnujCRM.Models;

//namespace AnujCRM.Services
//{
//    public interface IDealService
//    {
//        Task<PagedResult<DealDto>> GetAllAsync(int userId, string role, string? search, string? stage, int page, int pageSize);
//        Task<DealDto?> GetByIdAsync(int id);
//        Task<DealDto> CreateAsync(CreateDealDto dto, int userId);
//        Task<DealDto?> UpdateAsync(int id, CreateDealDto dto, int userId, string role);
//        Task<DealDto?> UpdateStageAsync(int id, UpdateDealStageDto dto, int userId, string role);
//        Task<bool> DeleteAsync(int id);
//        Task<List<object>> GetDealsForCalendar(DateTime start, DateTime end, int userId, string role, int? filterUserId = null, int? filterContactId = null);
//    }

//    public class DealService : IDealService
//    {
//        private readonly AppDbContext _db;
//        public DealService(AppDbContext db) => _db = db;

//        private static DealDto Map(Deal d) =>
//            new(
//                d.Id, d.Title,
//                d.ContactId, d.Contact?.Name,
//                d.CompanyId, d.Company?.Name,
//                d.OwnerId, d.Owner?.Name, d.Owner?.Phone,
//                d.Value, d.Stage, d.Probability,
//                d.CloseDate, d.Description,
//                d.CreatedAt, d.UpdatedAt,
//                d.Status, d.Type,
//                d.CreatedBy, d.UpdatedBy,
//                d.Priority
//            );

//        public async Task<PagedResult<DealDto>> GetAllAsync(
//            int userId, string role, string? search, string? stage, int page, int pageSize)
//        {
//            var q = _db.Deals
//                .Include(d => d.Contact)
//                .Include(d => d.Company)
//                .Include(d => d.Owner)
//                .AsQueryable();

//            if (role != "Admin")
//                q = q.Where(d => d.CreatedBy == userId);

//            if (!string.IsNullOrWhiteSpace(search))
//                q = q.Where(d => d.Title.Contains(search));

//            if (!string.IsNullOrWhiteSpace(stage) && stage != "All")
//                q = q.Where(d => d.Stage == stage);

//            var total = await q.CountAsync();
//            var items = await q.OrderByDescending(d => d.CreatedAt)
//                .Skip((page - 1) * pageSize)
//                .Take(pageSize)
//                .ToListAsync();

//            return new PagedResult<DealDto>(
//                items.Select(Map).ToList(),
//                total, page, pageSize,
//                (int)Math.Ceiling(total / (double)pageSize));
//        }

//        public async Task<DealDto?> GetByIdAsync(int id)
//        {
//            var d = await _db.Deals
//                .Include(x => x.Contact)
//                .Include(x => x.Company)
//                .Include(x => x.Owner)
//                .FirstOrDefaultAsync(x => x.Id == id);
//            return d == null ? null : Map(d);
//        }

//        public async Task<DealDto> CreateAsync(CreateDealDto dto, int userId)
//        {
//            if (dto.CloseDate.HasValue && dto.CloseDate.Value.Date < DateTime.UtcNow.Date)
//                throw new Exception("Close date cannot be in the past.");

//            var d = new Deal
//            {
//                Title = dto.Title,
//                ContactId = dto.ContactId,
//                CompanyId = dto.CompanyId,
//                OwnerId = userId,
//                Value = dto.Value,
//                Stage = dto.Stage,
//                Probability = dto.Probability,
//                CloseDate = dto.CloseDate,
//                Description = dto.Description,
//                Status = dto.Status,
//                Type = dto.Type,
//                Priority = dto.Priority,
//                CreatedBy = userId,
//                CreatedAt = DateTime.UtcNow
//            };

//            _db.Deals.Add(d);
//            await _db.SaveChangesAsync();

//            return await GetByIdAsync(d.Id) ?? throw new Exception("Failed to retrieve created deal");
//        }

//        public async Task<DealDto?> UpdateAsync(int id, CreateDealDto dto, int userId, string role)
//        {
//            var d = await _db.Deals.FindAsync(id);
//            if (d == null) return null;

//            if (role != "Admin" && d.CreatedBy != userId && d.OwnerId != userId)
//                return null;

//            if (dto.CloseDate.HasValue && dto.CloseDate.Value.Date < DateTime.UtcNow.Date)
//                throw new Exception("Close date cannot be in the past.");

//            d.Title = dto.Title;
//            d.ContactId = dto.ContactId;
//            d.CompanyId = dto.CompanyId;
//            d.OwnerId = dto.OwnerId ?? d.OwnerId;
//            d.Value = dto.Value;
//            d.Stage = dto.Stage;
//            d.Probability = dto.Probability;
//            d.CloseDate = dto.CloseDate;
//            d.Description = dto.Description;
//            d.Status = dto.Status;
//            d.Type = dto.Type;
//            d.Priority = dto.Priority;
//            d.UpdatedBy = userId;
//            d.UpdatedAt = DateTime.UtcNow;

//            await _db.SaveChangesAsync();
//            return await GetByIdAsync(id);
//        }

//        public async Task<DealDto?> UpdateStageAsync(int id, UpdateDealStageDto dto, int userId, string role)
//        {
//            var d = await _db.Deals.FindAsync(id);
//            if (d == null) return null;

//            if (role != "Admin" && d.CreatedBy != userId && d.OwnerId != userId)
//                return null;

//            d.Stage = dto.Stage;
//            d.Probability = dto.Probability;
//            d.UpdatedBy = userId;
//            d.UpdatedAt = DateTime.UtcNow;

//            await _db.SaveChangesAsync();
//            return await GetByIdAsync(id);
//        }

//        public async Task<bool> DeleteAsync(int id)
//        {
//            var d = await _db.Deals.FindAsync(id);
//            if (d == null) return false;
//            _db.Deals.Remove(d);
//            await _db.SaveChangesAsync();
//            return true;
//        }

//        public async Task<List<object>> GetDealsForCalendar(
//            DateTime start, DateTime end,
//            int userId, string role,
//            int? filterUserId = null,
//            int? filterContactId = null)
//        {
//            var query = _db.Deals
//                .Where(d => d.CloseDate != null &&
//                            d.CloseDate >= start &&
//                            d.CloseDate <= end);

//            if (role == "Admin")
//            {
//                if (filterUserId.HasValue)
//                    query = query.Where(d => d.CreatedBy == filterUserId.Value);
//            }
//            else
//            {
//                query = query.Where(d => d.CreatedBy == userId);

//                if (filterContactId.HasValue)
//                    query = query.Where(d => d.ContactId == filterContactId.Value);
//            }

//            return await query
//                .Select(d => new
//                {
//                    id = d.Id,
//                    title = d.Title,
//                    date = d.CloseDate,
//                    type = "deal",
//                    color = "blue",
//                    contactId = d.ContactId,
//                    createdBy = d.CreatedBy
//                })
//                .ToListAsync<object>();
//        }
//    }
//}


using Microsoft.EntityFrameworkCore;
using AnujCRM.Data;
using AnujCRM.DTOs;
using AnujCRM.Models;

namespace AnujCRM.Services
{
    public interface IDealService
    {
        Task<PagedResult<DealDto>> GetAllAsync(int userId, string role, string? search, string? stage, int page, int pageSize);
        Task<DealDto?> GetByIdAsync(int id);
        Task<DealDto> CreateAsync(CreateDealDto dto, int userId);
        Task<DealDto?> UpdateAsync(int id, CreateDealDto dto, int userId, string role);
        Task<DealDto?> UpdateStageAsync(int id, UpdateDealStageDto dto, int userId, string role);
        Task<bool> DeleteAsync(int id);
        Task<List<object>> GetDealsForCalendar(DateTime start, DateTime end, int userId, string role, int? filterUserId = null, int? filterContactId = null);
    }

    public class DealService : IDealService
    {
        private readonly AppDbContext _db;
        public DealService(AppDbContext db) => _db = db;

        private static DealDto Map(Deal d) =>
            new(
                d.Id, d.Title,
                d.ContactId, d.Contact?.Name,
                d.CompanyId, d.Company?.Name,
                d.OwnerId, d.Owner?.Name, d.Owner?.Phone,
                d.Value, d.Stage, d.Probability,
                d.CloseDate, d.Description,
                d.CreatedAt, d.UpdatedAt,
                d.Status, d.Type,
                d.CreatedBy, d.UpdatedBy,
                d.Priority
            );

        public async Task<PagedResult<DealDto>> GetAllAsync(
            int userId, string role, string? search, string? stage, int page, int pageSize)
        {
            var q = _db.Deals
                .Include(d => d.Contact)
                .Include(d => d.Company)
                .Include(d => d.Owner)
                .AsQueryable();

            // ─── ROLE FILTER ─────────────────────────────
            if (role == "Admin")
            {
                // Admin: See everything
            }
            else if (role == "SuperUser")
            {
                // SuperUser: See own deals + deals of users created by them
                var allowedUserIds = await _db.Users
                    .Where(u => u.Id == userId || u.CreatedBy == userId)
                    .Select(u => u.Id)
                    .ToListAsync();

                q = q.Where(d => d.CreatedBy.HasValue && allowedUserIds.Contains(d.CreatedBy.Value));
            }
            else // Normal User
            {
                q = q.Where(d => d.CreatedBy == userId);
            }
            // ───────────────────────────────────────────────

            if (!string.IsNullOrWhiteSpace(search))
                q = q.Where(d => d.Title.Contains(search));

            if (!string.IsNullOrWhiteSpace(stage) && stage != "All")
                q = q.Where(d => d.Stage == stage);

            var total = await q.CountAsync();
            var items = await q.OrderByDescending(d => d.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new PagedResult<DealDto>(
                items.Select(Map).ToList(),
                total, page, pageSize,
                (int)Math.Ceiling(total / (double)pageSize));
        }

        public async Task<DealDto?> GetByIdAsync(int id)
        {
            var d = await _db.Deals
                .Include(x => x.Contact)
                .Include(x => x.Company)
                .Include(x => x.Owner)
                .FirstOrDefaultAsync(x => x.Id == id);
            return d == null ? null : Map(d);
        }

        public async Task<DealDto> CreateAsync(CreateDealDto dto, int userId)
        {
            if (dto.CloseDate.HasValue && dto.CloseDate.Value.Date < DateTime.UtcNow.Date)
                throw new Exception("Close date cannot be in the past.");

            var d = new Deal
            {
                Title = dto.Title,
                ContactId = dto.ContactId,
                CompanyId = dto.CompanyId,
                OwnerId = userId,
                Value = dto.Value,
                Stage = dto.Stage,
                Probability = dto.Probability,
                CloseDate = dto.CloseDate,
                Description = dto.Description,
                Status = dto.Status,
                Type = dto.Type,
                Priority = dto.Priority,
                CreatedBy = userId,
                CreatedAt = DateTime.UtcNow
            };

            _db.Deals.Add(d);
            await _db.SaveChangesAsync();

            return await GetByIdAsync(d.Id) ?? throw new Exception("Failed to retrieve created deal");
        }

        public async Task<DealDto?> UpdateAsync(int id, CreateDealDto dto, int userId, string role)
        {
            var d = await _db.Deals.FindAsync(id);
            if (d == null) return null;

            // Check permissions
            bool canEdit = false;
            if (role == "Admin") canEdit = true;
            else if (role == "SuperUser")
            {
                var allowedUserIds = await _db.Users
                    .Where(u => u.Id == userId || u.CreatedBy == userId)
                    .Select(u => u.Id)
                    .ToListAsync();
                canEdit = d.CreatedBy.HasValue && allowedUserIds.Contains(d.CreatedBy.Value);
            }
            else
            {
                canEdit = d.CreatedBy == userId;
            }

            if (!canEdit) throw new UnauthorizedAccessException("You are not allowed to edit this deal");

            if (dto.CloseDate.HasValue && dto.CloseDate.Value.Date < DateTime.UtcNow.Date)
                throw new Exception("Close date cannot be in the past.");

            d.Title = dto.Title;
            d.ContactId = dto.ContactId;
            d.CompanyId = dto.CompanyId;
            d.OwnerId = dto.OwnerId ?? d.OwnerId;
            d.Value = dto.Value;
            d.Stage = dto.Stage;
            d.Probability = dto.Probability;
            d.CloseDate = dto.CloseDate;
            d.Description = dto.Description;
            d.Status = dto.Status;
            d.Type = dto.Type;
            d.Priority = dto.Priority;
            d.UpdatedBy = userId;
            d.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            return await GetByIdAsync(id);
        }

        public async Task<DealDto?> UpdateStageAsync(int id, UpdateDealStageDto dto, int userId, string role)
        {
            var d = await _db.Deals.FindAsync(id);
            if (d == null) return null;

            // Check permissions
            bool canEdit = false;
            if (role == "Admin") canEdit = true;
            else if (role == "SuperUser")
            {
                var allowedUserIds = await _db.Users
                    .Where(u => u.Id == userId || u.CreatedBy == userId)
                    .Select(u => u.Id)
                    .ToListAsync();
                canEdit = d.CreatedBy.HasValue && allowedUserIds.Contains(d.CreatedBy.Value);
            }
            else
            {
                canEdit = d.CreatedBy == userId;
            }

            if (!canEdit) throw new UnauthorizedAccessException();

            d.Stage = dto.Stage;
            d.Probability = dto.Probability;
            d.UpdatedBy = userId;
            d.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            return await GetByIdAsync(id);
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var d = await _db.Deals.FindAsync(id);
            if (d == null) return false;
            _db.Deals.Remove(d);
            await _db.SaveChangesAsync();
            return true;
        }

        public async Task<List<object>> GetDealsForCalendar(
            DateTime start, DateTime end,
            int userId, string role,
            int? filterUserId = null,
            int? filterContactId = null)
        {
            var query = _db.Deals
                .Where(d => d.CloseDate != null &&
                            d.CloseDate >= start &&
                            d.CloseDate <= end);

            // ─── CALENDAR ROLE FILTER ─────────────────────
            if (role == "Admin")
            {
                if (filterUserId.HasValue)
                    query = query.Where(d => d.CreatedBy == filterUserId.Value);
            }
            else if (role == "SuperUser")
            {
                // SuperUser sees own deals + deals of users created by them
                var allowedUserIds = await _db.Users
                    .Where(u => u.Id == userId || u.CreatedBy == userId)
                    .Select(u => u.Id)
                    .ToListAsync();

                query = query.Where(d => d.CreatedBy.HasValue && allowedUserIds.Contains(d.CreatedBy.Value));

                if (filterUserId.HasValue)
                {
                    // Ensure the filtered user belongs to this SuperUser's hierarchy
                    if (allowedUserIds.Contains(filterUserId.Value))
                        query = query.Where(d => d.CreatedBy == filterUserId.Value);
                }
            }
            else // Normal User
            {
                query = query.Where(d => d.CreatedBy == userId);

                if (filterContactId.HasValue)
                    query = query.Where(d => d.ContactId == filterContactId.Value);
            }
            // ───────────────────────────────────────────────

            return await query
                .Select(d => new
                {
                    id = d.Id,
                    title = d.Title,
                    date = d.CloseDate,
                    type = "deal",
                    color = "blue",
                    contactId = d.ContactId,
                    createdBy = d.CreatedBy,

                    // Company details for Calendar
                    companyId = d.CompanyId,
                    companyName = d.Company != null
                    ? d.Company.Name
                    : null
                })
                .ToListAsync<object>();
        }
    }
}