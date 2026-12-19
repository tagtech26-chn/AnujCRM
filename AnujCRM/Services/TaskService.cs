using AnujCRM.Data;
using AnujCRM.DTOs;
using AnujCRM.Models;
using Microsoft.EntityFrameworkCore;

namespace AnujCRM.Services
{
    public interface ITaskService
    {
        Task<PagedResult<TaskDto>> GetAllAsync(string? search,string? status,string? priority,int page,int pageSize,int userId,string role);
        Task<TaskDto?> GetByIdAsync(int id);
        Task<TaskDto> CreateAsync(CreateTaskDto dto, int createdBy);
        Task<TaskDto?> UpdateAsync(int id,CreateTaskDto dto,int updatedBy,string role);
        Task<bool> DeleteAsync(int id, int userId, string role);
        Task<TaskDto?> ToggleCompleteAsync(int id,string? remarks,int userId,string role);
    }
    public class TaskService : ITaskService
    {
        private readonly AppDbContext _db;
        public TaskService(AppDbContext db)
        {
            _db = db;
        }
        private async Task<string?> ResolveCompanyName(string? companyId)
        {
            if (string.IsNullOrEmpty(companyId))
                return null;

            if (!int.TryParse(companyId, out int id))
                return companyId;

            var company = await _db.Companies.FindAsync(id);
            return company?.Name;
        }

        private static TaskDto Map(TaskItem t, string? companyName)
        {
            return new TaskDto(t.Id,t.Title,t.AssignedTo,t.AssignedUser != null ? t.AssignedUser.Name : null,t.Type,t.DueDate,t.Company,companyName,t.ContactId,t.Contact != null ? t.Contact.Name : null,t.DealId,t.Deal != null ? t.Deal.Title : null,t.Status,t.Priority,t.Description,t.Remarks,t.CreatedAt,t.CreatedBy,t.UpdatedAt,t.UpdatedBy);
        }
        private async Task<bool> CanEditTask(TaskItem task, int userId, string role)
        {
            if (role == "Admin")
                return true;

            if (role == "SuperUser")
            {
                if (task.CreatedBy == userId)
                    return true;

                var subUserIds = await _db.Users
                    .Where(u => u.CreatedBy == userId && u.Role == "User")
                    .Select(u => u.Id)
                    .ToListAsync();

                if (task.CreatedBy != null &&
                    subUserIds.Contains(task.CreatedBy.Value))
                    return true;
            }
            if (role == "User")
            {
                if (task.CreatedBy == userId)
                    return true;
            }
            return false;
        }

        public async Task<PagedResult<TaskDto>> GetAllAsync(string? search,string? status,string? priority,int page,int pageSize,int userId,string role)
        {
            var q = _db.Tasks
                .Include(t => t.AssignedUser)
                .Include(t => t.Contact)
                .Include(t => t.Deal)
                .AsQueryable();

            if (role == "Admin")
            {

            }
            else if (role == "SuperUser")
            {
                var subUserIds = await _db.Users
                    .Where(u => u.CreatedBy == userId && u.Role == "User")
                    .Select(u => u.Id)
                    .ToListAsync();

                subUserIds.Add(userId);

                q = q.Where(t =>(t.CreatedBy != null &&subUserIds.Contains(t.CreatedBy.Value))||(t.AssignedTo != null && subUserIds.Contains(t.AssignedTo.Value)));
            }
            else if (role == "User")
            {
                q = q.Where(t =>(t.CreatedBy != null &&t.CreatedBy == userId)||(t.AssignedTo != null && t.AssignedTo == userId));
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                q = q.Where(t =>t.Title.Contains(search)||(t.Description != null && t.Description.Contains(search))||(t.Remarks != null &&t.Remarks.Contains(search)));
            }

            if (!string.IsNullOrWhiteSpace(status) &&
                status != "All")
            {
                q = q.Where(t => t.Status == status);
            }

            if (!string.IsNullOrWhiteSpace(priority) &&
                priority != "All")
            {
                q = q.Where(t => t.Priority == priority);
            }

            var total = await q.CountAsync();

            var items = await q
                .OrderByDescending(t => t.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var companyIds = items
                .Where(t =>
                    !string.IsNullOrEmpty(t.Company) &&
                    int.TryParse(t.Company, out _))
                .Select(t => int.Parse(t.Company!))
                .Distinct()
                .ToList();

            var companyMap = await _db.Companies
                .Where(c => companyIds.Contains(c.Id))
                .ToDictionaryAsync(c => c.Id, c => c.Name);

            var dtos = items.Select(t =>
            {
                string? companyName = null;

                if (!string.IsNullOrEmpty(t.Company) &&
                    int.TryParse(t.Company, out int cId))
                {
                    companyMap.TryGetValue(cId, out companyName);
                }

                return Map(t, companyName);

            }).ToList();

            return new PagedResult<TaskDto>(dtos,total,page,pageSize,(int)Math.Ceiling(total / (double)pageSize));
        }

        public async Task<TaskDto?> GetByIdAsync(int id)
        {
            var task = await _db.Tasks
                .Include(t => t.AssignedUser)
                .Include(t => t.Contact)
                .Include(t => t.Deal)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (task == null)
                return null;

            var companyName = await ResolveCompanyName(task.Company);

            return Map(task, companyName);
        }

        public async Task<TaskDto> CreateAsync(CreateTaskDto dto,int createdBy)
        {
            var task = new TaskItem
            {
                Title = dto.Title,AssignedTo = dto.AssignedTo,Type = dto.Type,DueDate = dto.DueDate,Company = dto.Company,ContactId = dto.ContactId,DealId = dto.DealId,Status = dto.Status,Priority = dto.Priority,Description = dto.Description,Remarks = dto.Remarks,CreatedAt = DateTime.Now,CreatedBy = createdBy
            };

            _db.Tasks.Add(task);

            await _db.SaveChangesAsync();

            return await GetByIdAsync(task.Id)
                ?? throw new Exception("Task creation failed");
        }

        public async Task<TaskDto?> UpdateAsync(int id,CreateTaskDto dto,int updatedBy,string role)
        {
            var task = await _db.Tasks.FindAsync(id);

            if (task == null)
                return null;

            bool canFullyEdit = await CanEditTask(task, updatedBy, role);

            bool isAssigned = task.AssignedTo == updatedBy;

            if (!canFullyEdit && !isAssigned)
                return null;

            if (canFullyEdit)
            {
                task.Title = dto.Title;
                task.AssignedTo = dto.AssignedTo;
                task.Type = dto.Type;
                task.DueDate = dto.DueDate;
                task.Company = dto.Company;
                task.ContactId = dto.ContactId;
                task.DealId = dto.DealId;
                task.Status = dto.Status;
                task.Priority = dto.Priority;
                task.Description = dto.Description;
                task.Remarks = dto.Remarks;
            }
            else if (isAssigned)
            {
                task.Status = dto.Status;

                if (dto.Status == "Completed")
                {
                    task.Remarks = dto.Remarks;
                }
            }

            task.UpdatedAt = DateTime.Now;
            task.UpdatedBy = updatedBy;

            await _db.SaveChangesAsync();

            return await GetByIdAsync(task.Id);
        }

        public async Task<bool> DeleteAsync(int id,int userId,string role)
        {
            var task = await _db.Tasks.FindAsync(id);

            if (task == null)
                return false;

            if (!await CanEditTask(task, userId, role))
                return false;

            _db.Tasks.Remove(task);

            await _db.SaveChangesAsync();

            return true;
        }

        public async Task<TaskDto?> ToggleCompleteAsync(int id,string? remarks,int userId,string role)
        {
            var task = await _db.Tasks.FindAsync(id);

            if (task == null)
                return null;

            bool canToggle = false;

            if (role == "Admin")
                canToggle = true;
            else if (await CanEditTask(task, userId, role))
                canToggle = true;
            else if (task.AssignedTo == userId)
                canToggle = true;

            if (!canToggle)
                return null;

            bool completing = task.Status != "Completed";

            task.Status = completing
                ? "Completed"
                : "Open";

            if (completing)
            {
                task.Remarks = remarks;
            }
            else
            {
                task.Remarks = null;
            }

            task.UpdatedAt = DateTime.Now;
            task.UpdatedBy = userId;

            await _db.SaveChangesAsync();

            return await GetByIdAsync(task.Id);
        }
    }
}