using Microsoft.EntityFrameworkCore;
using AnujCRM.Data;
using AnujCRM.DTOs;
using AnujCRM.Models;

namespace AnujCRM.Services
{
    public interface ICalendarService
    {
        Task<List<CalendarEventDto>> GetByMonthAsync(int year,int month,int currentUserId,string role,int? filterUserId = null,int? filterContactId = null);
        Task<CalendarEventDto?> GetByIdAsync(int id);
        Task<CalendarEventDto> CreateAsync(CreateCalendarEventDto dto, int userId);
        Task<CalendarEventDto?> UpdateAsync(int id, CreateCalendarEventDto dto, int userId);
        Task<bool> DeleteAsync(int id, int userId);
    }

    public class CalendarService : ICalendarService
    {
        private readonly AppDbContext _db;
        public CalendarService(AppDbContext db)
        {
            _db = db;
        }
        private static CalendarEventDto Map(CalendarEvent e)
        {
            return new CalendarEventDto(e.Id,e.Title,e.Date,e.StartTime,e.EndTime,e.Color,e.Type,e.Description,e.Attendees,e.DealId,e.Deal != null ? e.Deal.Title : null,e.ContactId,
                e.Contact != null ? e.Contact.Name : null,e.Status,e.Venue,e.Location,e.CreatedById,e.CreatedBy != null ? e.CreatedBy.Name : null,e.CreatedAt,e.UpdatedBy,null,
                e.UpdatedAt);
        }

        public async Task<List<CalendarEventDto>> GetByMonthAsync(int year,int month,int currentUserId,string role,int? filterUserId = null,int? filterContactId = null)
        {
            var start = new DateTime(year, month, 1);
            var end = start.AddMonths(1);

            var query = _db.CalendarEvents
                .Include(e => e.Deal)
                .Include(e => e.Contact)
                .Include(e => e.CreatedBy)
                .Where(e => e.Date >= start && e.Date < end)
                .AsQueryable();

            if (role == "Admin")
            {
                // FULL ACCESS
            }
            else if (role == "SuperUser")
            {
                var allowedUserIds = await _db.Users
                    .Where(u => u.Id == currentUserId || u.CreatedBy == currentUserId)
                    .Select(u => u.Id)
                    .ToListAsync();

                query = query.Where(e => allowedUserIds.Contains(e.CreatedById));
            }
            else
            {
                query = query.Where(e => e.CreatedById == currentUserId);
            }

            if (filterUserId.HasValue)
                query = query.Where(e => e.CreatedById == filterUserId);

            if (filterContactId.HasValue)
                query = query.Where(e => e.ContactId == filterContactId);

            var data = await query
                .OrderBy(e => e.Date)
                .ThenBy(e => e.StartTime)
                .ToListAsync();

            return data.Select(Map).ToList();
        }

        public async Task<CalendarEventDto?> GetByIdAsync(int id)
        {
            var e = await _db.CalendarEvents
                .Include(x => x.Deal)
                .Include(x => x.Contact)
                .Include(x => x.CreatedBy)
                .FirstOrDefaultAsync(x => x.Id == id);

            return e == null ? null : Map(e);
        }

        public async Task<CalendarEventDto> CreateAsync(CreateCalendarEventDto dto, int userId)
        {
            var e = new CalendarEvent
            {
                Title = dto.Title,
                Date = dto.Date,
                StartTime = dto.StartTime,
                EndTime = dto.EndTime,
                Color = dto.Color ?? "blue",
                Type = dto.Type ?? "Meeting",
                Description = dto.Description,
                Attendees = dto.Attendees,
                DealId = dto.DealId,
                ContactId = dto.ContactId,
                Status = dto.Status ?? "Pending",
                Venue = dto.Venue,
                Location = dto.Location,
                CreatedById = userId,
                CreatedAt = DateTime.UtcNow
            };

            _db.CalendarEvents.Add(e);
            await _db.SaveChangesAsync();

            return await GetByIdAsync(e.Id)!;
        }

        public async Task<CalendarEventDto?> UpdateAsync(int id, CreateCalendarEventDto dto, int userId)
        {
            var e = await _db.CalendarEvents.FirstOrDefaultAsync(x => x.Id == id);
            if (e == null) return null;

            var user = await _db.Users.FirstAsync(x => x.Id == userId);

            bool canEdit = false;

            if (user.Role == "Admin")
                canEdit = true;

            else if (user.Role == "SuperUser")
            {
                var allowedIds = await _db.Users
                    .Where(u => u.Id == userId || u.CreatedBy == userId)
                    .Select(u => u.Id)
                    .ToListAsync();
                canEdit = allowedIds.Contains(e.CreatedById);
            }
            else
                canEdit = e.CreatedById == userId;

            if (!canEdit)
                throw new UnauthorizedAccessException();

            e.Title = dto.Title;
            e.Date = dto.Date;
            e.StartTime = dto.StartTime;
            e.EndTime = dto.EndTime;
            e.Color = dto.Color ?? e.Color;
            e.Type = dto.Type ?? e.Type;
            e.Description = dto.Description;
            e.Attendees = dto.Attendees;
            e.DealId = dto.DealId;
            e.ContactId = dto.ContactId;
            e.Status = dto.Status ?? e.Status;
            e.Venue = dto.Venue;
            e.Location = dto.Location;
            e.UpdatedBy = userId;
            e.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();

            return await GetByIdAsync(e.Id);
        }

        public async Task<bool> DeleteAsync(int id, int userId)
        {
            var e = await _db.CalendarEvents.FirstOrDefaultAsync(x => x.Id == id);
            if (e == null) return false;

            var user = await _db.Users.FirstAsync(x => x.Id == userId);

            bool canDelete = false;

            if (user.Role == "Admin")
                canDelete = true;

            else if (user.Role == "SuperUser")
            {
                var allowedIds = await _db.Users
                    .Where(u => u.Id == userId || u.CreatedBy == userId)
                    .Select(u => u.Id)
                    .ToListAsync();
                canDelete = allowedIds.Contains(e.CreatedById);
            }
            else
                canDelete = e.CreatedById == userId;

            if (!canDelete) return false;

            _db.CalendarEvents.Remove(e);
            await _db.SaveChangesAsync();

            return true;
        }
    }
}