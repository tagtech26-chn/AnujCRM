//using Microsoft.EntityFrameworkCore;
//using AnujCRM.Data;
//using AnujCRM.DTOs;

//namespace AnujCRM.Services
//{
//    public interface IDashboardService
//    {
//        Task<DashboardMetricsDto> GetMetricsAsync();
//    }

//    public class DashboardService : IDashboardService
//    {
//        private readonly AppDbContext _db;
//        public DashboardService(AppDbContext db) => _db = db;

//        public async Task<DashboardMetricsDto> GetMetricsAsync()
//        {
//            var today = DateTime.Today;

//            var totalContacts = await _db.Contacts.CountAsync();
//            var activeContacts = await _db.Contacts.CountAsync(c => c.Status == "Active");
//            var totalCompanies = await _db.Companies.CountAsync();
//            var totalDeals = await _db.Deals.CountAsync();
//            var openDeals = await _db.Deals.CountAsync(d => !new[] { "Won", "Lost" }.Contains(d.Stage));
//            var wonRevenue = await _db.Deals.Where(d => d.Stage == "Won").SumAsync(d => d.Value);
//            var totalPipeline = await _db.Deals.SumAsync(d => d.Value);
//            var openTasks = await _db.Tasks.CountAsync(t => t.Status == "Open");
//            var todayEvents = await _db.CalendarEvents.CountAsync(e => e.Date.Date == today);

//            var wonCount = await _db.Deals.CountAsync(d => d.Stage == "Won");
//            var closedCount = await _db.Deals.CountAsync(d => d.Stage == "Won" || d.Stage == "Lost");

//            var winRate = closedCount > 0 ? (int)((wonCount * 100.0) / closedCount) : 0;

//            var stages = new[] { "New", "Proposal", "Negotiation", "Won", "Lost" };
//            var stageBreakdown = new List<StageSummaryDto>();

//            foreach (var s in stages)
//            {
//                var cnt = await _db.Deals.CountAsync(d => d.Stage == s);
//                var val = await _db.Deals.Where(d => d.Stage == s).SumAsync(d => d.Value);

//                stageBreakdown.Add(new StageSummaryDto(s, cnt, val));
//            }

//            return new DashboardMetricsDto(
//                totalContacts,
//                activeContacts,
//                totalCompanies,
//                totalDeals,
//                openDeals,
//                wonRevenue,
//                totalPipeline,
//                openTasks,
//                todayEvents,
//                winRate,
//                stageBreakdown
//            );
//        }
//    }
//}


using AnujCRM.Data;
using AnujCRM.DTOs;
using AnujCRM.Models;
using Microsoft.EntityFrameworkCore;

namespace AnujCRM.Services
{
    public interface IDashboardService
    {
        Task<DashboardMetricsDto> GetMetricsAsync(int userId, string role);
    }

    public class DashboardService : IDashboardService
    {
        private readonly AppDbContext _db;
        public DashboardService(AppDbContext db) => _db = db;

        public async Task<DashboardMetricsDto> GetMetricsAsync(int userId, string role)
        {
            var today = DateTime.Today;

            IQueryable<Contact> contactsQuery = _db.Contacts;
            IQueryable<Deal> dealsQuery = _db.Deals;
            IQueryable<Company> companiesQuery = _db.Companies;
            IQueryable<TaskItem> tasksQuery = _db.Tasks;
            IQueryable<CalendarEvent> eventsQuery = _db.CalendarEvents;

            if (role.ToLower() == "superuser")
            {
                var subUserIds = await _db.Users
                    .Where(u => u.CreatedBy == userId)
                    .Select(u => u.Id)
                    .ToListAsync();

                subUserIds.Add(userId); 

                dealsQuery = dealsQuery.Where(d => d.CreatedBy != null && subUserIds.Contains(d.CreatedBy.Value));
                companiesQuery = companiesQuery.Where(c => c.CreatedBy != null && subUserIds.Contains(c.CreatedBy.Value));
                tasksQuery = tasksQuery.Where(t => t.AssignedTo != null && subUserIds.Contains(t.AssignedTo.Value));
                eventsQuery = eventsQuery.Where(e => subUserIds.Contains(e.CreatedById));

                contactsQuery = contactsQuery.Where(c => c.CreatedBy != null && subUserIds.Contains(c.CreatedBy.Value));
            }
            else if (role.ToLower() == "user")
            {
                dealsQuery = dealsQuery.Where(d => d.CreatedBy == userId);
                companiesQuery = companiesQuery.Where(c => c.CreatedBy == userId);
                tasksQuery = tasksQuery.Where(t => t.AssignedTo == userId);
                eventsQuery = eventsQuery.Where(e => e.CreatedById == userId);

                contactsQuery = contactsQuery.Where(c => c.CreatedBy == userId);
            }

            var totalContacts = await contactsQuery.CountAsync();
            var activeContacts = await contactsQuery.CountAsync(c => c.Status == "Active");

            var totalCompanies = await companiesQuery.CountAsync();

            var totalDeals = await dealsQuery.CountAsync();
            var openDeals = await dealsQuery.CountAsync(d => !new[] { "Won", "Lost" }.Contains(d.Stage));

            decimal wonRevenue = await dealsQuery.Where(d => d.Stage == "Won").SumAsync(d => d.Value);
            decimal totalPipeline = await dealsQuery.SumAsync(d => d.Value);

            var openTasks = await tasksQuery.CountAsync(t => t.Status == "Open");
            var todayEvents = await eventsQuery.CountAsync(e => e.Date.Date == today);

            var wonCount = await dealsQuery.CountAsync(d => d.Stage == "Won");
            var closedCount = await dealsQuery.CountAsync(d => d.Stage == "Won" || d.Stage == "Lost");

            var winRate = closedCount > 0 ? (int)((wonCount * 100.0) / closedCount) : 0;

            var stages = new[] { "New", "Proposal", "Negotiation", "Won", "Lost" };
            var stageBreakdown = new List<StageSummaryDto>();

            foreach (var s in stages)
            {
                var cnt = await dealsQuery.CountAsync(d => d.Stage == s);
                decimal val = await dealsQuery.Where(d => d.Stage == s).SumAsync(d => d.Value);

                stageBreakdown.Add(new StageSummaryDto(s, cnt, val));
            }

            return new DashboardMetricsDto(
                totalContacts,activeContacts,totalCompanies,totalDeals,openDeals,wonRevenue,totalPipeline,openTasks,todayEvents,winRate,stageBreakdown
            );
        }
    }
}