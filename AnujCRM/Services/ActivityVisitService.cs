using AnujCRM.Data;
using AnujCRM.DTOs;
using AnujCRM.Models;
//using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
//using System.IO;

namespace AnujCRM.Services
{
    public interface IActivityVisitService
    {
        Task<object> CheckInAsync(CreateCheckInDto dto);
        Task<object> CheckOutAsync(CheckOutDto dto);
        Task<List<ActivityVisitDto>> GetVisitAsync(int calendarEventId, int userId);
        Task<List<ActivityVisitDto>> GetVisitForDealAsync(int dealId, int userId);
        //Task<byte[]> ExportExcelAsync(int userId,DateTime fromDate,DateTime toDate);
    }

    public class ActivityVisitService : IActivityVisitService
    {
        private readonly AppDbContext _context;
        private readonly ILogger<ActivityVisitService> _logger;

        public ActivityVisitService(AppDbContext context, ILogger<ActivityVisitService> logger)
        {
            _context = context;
            _logger = logger;
        }

        // ───────────────────────── CHECK-IN ─────────────────────────
        public async Task<object> CheckInAsync(CreateCheckInDto dto)
        {
            bool isDeal = dto.DealId.HasValue && dto.DealId.Value > 0;
            bool isEvent = dto.CalendarEventId.HasValue && dto.CalendarEventId.Value > 0;

            if (isDeal && isEvent)
                return new { message = "Invalid Request: Cannot check in to both a Deal and Event simultaneously." };

            if (!isDeal && !isEvent)
                return new { message = "Invalid Request: Must provide either DealId or CalendarEventId." };

            if (dto.UserId <= 0)
                return new { message = "Invalid User ID" };

            if (isDeal)
            {
                bool dealExists = await _context.Deals.AnyAsync(x => x.Id == dto.DealId.Value);
                if (!dealExists) return new { message = "Deal not found" };
            }
            else if (isEvent)
            {
                bool eventExists = await _context.CalendarEvents.AnyAsync(x => x.Id == dto.CalendarEventId.Value);
                if (!eventExists) return new { message = "Calendar event not found" };
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                //bool alreadyCheckedIn = await _context.ActivityVisits
                //    .AnyAsync(x =>
                //        (isDeal ? x.DealId == dto.DealId.Value : x.CalendarEventId == dto.CalendarEventId.Value) &&
                //        x.UserId == dto.UserId &&
                //        x.Status == "InProgress");

                //if (alreadyCheckedIn)
                //    return new { message = "Already checked in for this item" };

                bool alreadyCheckedIn = await _context.ActivityVisits.AnyAsync(x =>x.UserId == dto.UserId &&x.Status == "InProgress");
                if (alreadyCheckedIn)
                {
                    return new
                    {
                        success = false,
                        message = "Please check out from your previous activity first."
                    };
                }

                //Console.WriteLine("==================================");
                //Console.WriteLine("Address received from Frontend:");
                //Console.WriteLine(dto.CheckInAddress);
                //Console.WriteLine("Latitude: " + dto.CheckInLatitude);
                //Console.WriteLine("Longitude: " + dto.CheckInLongitude);
                //Console.WriteLine("==================================");

                var visit = new ActivityVisit
                {
                    CalendarEventId = isDeal ? (int?)null : dto.CalendarEventId.Value,
                    DealId = isDeal ? dto.DealId.Value : (int?)null,

                    UserId = dto.UserId,
                    CheckInTime = DateTime.Now,
                    CheckInLatitude = dto.CheckInLatitude,
                    CheckInLongitude = dto.CheckInLongitude,
                    CheckInAddress = dto.CheckInAddress,
                    Status = "InProgress", 
                    CreatedBy = dto.CreatedBy,
                    CreatedDate = DateTime.Now
                };

                _context.ActivityVisits.Add(visit);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                string typeStr = isDeal ? "Deal" : "Event";
                int idVal = isDeal ? dto.DealId.Value : dto.CalendarEventId.Value;
                _logger.LogInformation("User {UserId} checked into {Type} ID {Id}", dto.UserId, typeStr, idVal);

                return new { message = "Check-in successful", id = visit.Id };
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Check-In Failed");
                throw;
            }
        }

        // ───────────────────────── CHECK-OUT ─────────────────────────
        public async Task<object> CheckOutAsync(CheckOutDto dto)
        {
            bool isDeal = dto.DealId.HasValue && dto.DealId.Value > 0;
            bool isEvent = dto.CalendarEventId.HasValue && dto.CalendarEventId.Value > 0;

            if (!isDeal && !isEvent)
                return new { message = "Invalid Request: Must provide either DealId or CalendarEventId" };

            if (dto.UserId <= 0)
                return new { message = "Invalid User ID" };

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                string typeStr = isDeal ? "Deal" : "Event";
                int idVal = isDeal ? dto.DealId.Value : dto.CalendarEventId.Value;
                _logger.LogInformation("CheckOut attempt: {Type}Id={Id}, UserId={UserId}", typeStr, idVal, dto.UserId);

                //var visit = await _context.ActivityVisits
                //    .Where(x =>
                //        (isDeal ? x.DealId == dto.DealId.Value : x.CalendarEventId == dto.CalendarEventId.Value) &&
                //        x.UserId == dto.UserId)
                //    .OrderByDescending(x => x.CreatedDate)
                //    .FirstOrDefaultAsync();

                //if (visit == null)
                //{
                //    return new { message = "No check-in record found. Please check in first." };
                //}

                //if (visit.Status == "Completed")
                //    return new { message = "Already checked out for this item", id = visit.Id };

                //if (visit.Status != "InProgress")
                //    return new { message = $"Cannot check out. Current status: {visit.Status}" };

                var visit = await _context.ActivityVisits.Where(x =>x.UserId == dto.UserId && x.Status == "InProgress" && x.CheckOutTime == null &&
                        (isDeal
                            ? x.DealId == dto.DealId.Value
                            : x.CalendarEventId == dto.CalendarEventId.Value)).OrderByDescending(x => x.CreatedDate).FirstOrDefaultAsync();

                if (visit == null)
                {
                    return new
                    {
                        success = false,
                        message = "No active check-in found for this activity."
                    };
                }

                visit.CheckOutTime = DateTime.Now;
                visit.CheckOutLatitude = dto.CheckOutLatitude;
                visit.CheckOutLongitude = dto.CheckOutLongitude;
                visit.CheckOutAddress = dto.CheckOutAddress;
                visit.Remarks = dto.Remarks ?? "";
                visit.Status = "Completed";
                visit.UpdatedBy = dto.UpdatedBy;
                visit.UpdatedDate = DateTime.Now;

                if (visit.CheckInTime.HasValue && visit.CheckOutTime.HasValue)
                {
                    visit.DurationMinutes = (int)Math.Ceiling((visit.CheckOutTime.Value - visit.CheckInTime.Value).TotalMinutes);
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                _logger.LogInformation("User {UserId} checked out. Duration: {Duration} min", dto.UserId, visit.DurationMinutes);
                return new { message = "Check-out successful", id = visit.Id };
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Check-Out Failed");
                throw;
            }
        }

        // ───────────────────────── VIEW VISIT (Event) ─────────────────────────
        public async Task<List<ActivityVisitDto>> GetVisitAsync(int calendarEventId, int userId)
        {
            return await _context.ActivityVisits
                .Where(x => x.CalendarEventId == calendarEventId && x.UserId == userId)
                .OrderByDescending(x => x.CreatedDate)
               .Select(x => new ActivityVisitDto(x.Id,x.CalendarEventId,x.UserId,x.DealId,x.CheckInTime,x.CheckOutTime,x.CheckInLatitude,x.CheckInLongitude,x.CheckOutLatitude,x.CheckOutLongitude,x.CheckInAddress,x.CheckOutAddress, x.DurationMinutes,x.Remarks,x.Status,x.CreatedDate,x.CreatedBy,x.UpdatedDate,x.UpdatedBy)).ToListAsync();
        }

        // ───────────────────────── VIEW VISIT (Deal) ─────────────────────────
        public async Task<List<ActivityVisitDto>> GetVisitForDealAsync(int dealId, int userId)
        {
            return await _context.ActivityVisits
                .Where(x => x.DealId == dealId && x.UserId == userId)
                .OrderByDescending(x => x.CreatedDate)
                .Select(x => new ActivityVisitDto(x.Id,x.CalendarEventId,x.UserId,x.DealId,x.CheckInTime,x.CheckOutTime,x.CheckInLatitude,x.CheckInLongitude,x.CheckOutLatitude,x.CheckOutLongitude,x.CheckInAddress,x.CheckOutAddress,x.DurationMinutes,x.Remarks,x.Status,x.CreatedDate,x.CreatedBy,x.UpdatedDate,x.UpdatedBy)).ToListAsync();
        }

        // ───────────────────────── Export Excel ─────────────────────────
        //public async Task<byte[]> ExportExcelAsync(int userId, DateTime fromDate, DateTime toDate)
        //{
        //    fromDate = fromDate.Date;
        //    toDate = toDate.Date.AddDays(1).AddTicks(-1);

        //    // NEW: look up the employee independently of whether they have any visits
        //    var employee = await _context.Users
        //        .Where(u => u.Id == userId)
        //        .Select(u => new { u.Name })
        //        .FirstOrDefaultAsync();

        //    var visits = await _context.ActivityVisits
        //        .Where(x => x.UserId == userId &&
        //                    x.CheckInTime >= fromDate &&
        //                    x.CheckInTime <= toDate)
        //        .Include(x => x.User)
        //        .Include(x => x.Deal)
        //            .ThenInclude(d => d.Company)
        //        .Include(x => x.Deal)
        //            .ThenInclude(d => d.Contact)
        //        .Include(x => x.CalendarEvent)
        //            .ThenInclude(c => c.Contact)
        //        .Include(x => x.CalendarEvent)
        //            .ThenInclude(c => c.Deal)
        //                .ThenInclude(d => d.Company)
        //        .OrderBy(x => x.CheckInTime)
        //        .ToListAsync();

        //    var templatePath = Path.Combine(
        //        Directory.GetCurrentDirectory(),
        //        "Templates",
        //        "ANUJCRM_ActivityVisit_Report.xlsx");

        //    using var workbook = new XLWorkbook(templatePath);
        //    var ws = workbook.Worksheet(1);

        //    // CHANGED: use employee.Name instead of visits.FirstOrDefault()?.User?.Name
        //    ws.Cell("B4").Value = employee?.Name ?? "Unknown User";
        //    ws.Cell("B5").Value = $"{fromDate:dd-MM-yyyy} To {toDate:dd-MM-yyyy}";
        //    ws.Cell("B6").Value = DateTime.Now.ToString("dd-MM-yyyy HH:mm");
        //    ws.Cell("B7").Value = visits.Count;
        //    ws.Cell("B8").Value = visits.Count(x => x.DealId != null);
        //    ws.Cell("B9").Value = visits.Count(x => x.CalendarEventId != null);
        //    ws.Cell("B10").Value = visits.Count(x => x.Status == "Completed");
        //    ws.Cell("B11").Value = visits.Count(x => x.Status != "Completed");

        //    int row = 15;
        //    int sno = 1;

        //    foreach (var item in visits)
        //    {
        //        string durationText = "";

        //        if (item.CheckInTime.HasValue && item.CheckOutTime.HasValue)
        //        {
        //            TimeSpan duration = item.CheckOutTime.Value - item.CheckInTime.Value;

        //            if (duration.TotalHours >= 1)
        //            {
        //                durationText = $"{(int)duration.TotalHours} hr {duration.Minutes} min {duration.Seconds} sec";
        //            }
        //            else if (duration.TotalMinutes >= 1)
        //            {
        //                durationText = duration.Seconds == 0
        //                    ? $"{(int)duration.TotalMinutes} min"
        //                    : $"{(int)duration.TotalMinutes} min {duration.Seconds} sec";
        //            }
        //            else
        //            {
        //                durationText = $"{duration.Seconds} sec";
        //            }
        //        }

        //        string companyAddress = "";

        //        if (item.Deal?.Company != null)
        //        {
        //            companyAddress =
        //                $"{item.Deal.Company.Address}, " +
        //                $"{item.Deal.Company.City}, " +
        //                $"{item.Deal.Company.State} - {item.Deal.Company.Pincode}";
        //        }
        //        else if (item.CalendarEvent?.Deal?.Company != null)
        //        {
        //            var company = item.CalendarEvent.Deal.Company;

        //            companyAddress =
        //                $"{company.Address}, " +
        //                $"{company.City}, " +
        //                $"{company.State} - {company.Pincode}";
        //        }

        //        string checkInAddress = item.CheckInAddress ?? "";
        //        string checkOutAddress = item.CheckOutAddress ?? "";

        //        ws.Cell(row, 1).Value = sno++;
        //        ws.Cell(row, 2).Value = item.User?.Name ?? "";

        //        ws.Cell(row, 3).Value =
        //            item.Deal?.Company?.Name ??
        //            item.CalendarEvent?.Deal?.Company?.Name ??
        //            "";

        //        ws.Cell(row, 4).Value =
        //            item.Deal?.Contact?.Name ??
        //            item.CalendarEvent?.Contact?.Name ??
        //            "";

        //        ws.Cell(row, 5).Value =
        //            item.DealId != null ? "Deal Visit" : "Calendar Event";

        //        ws.Cell(row, 6).Value =
        //            item.Deal?.Title ??
        //            item.CalendarEvent?.Title ??
        //            "";

        //        ws.Cell(row, 7).Value = item.CheckInTime?.ToString("dd-MM-yyyy HH:mm");
        //        ws.Cell(row, 8).Value = item.CheckOutTime?.ToString("dd-MM-yyyy HH:mm");
        //        ws.Cell(row, 9).Value = durationText;
        //        ws.Cell(row, 10).Value = item.Status;
        //        ws.Cell(row, 11).Value = companyAddress;
        //        ws.Cell(row, 12).Value = checkInAddress;
        //        ws.Cell(row, 13).Value = checkOutAddress;

        //        row++;
        //    }

    
        //    if (row > 15)
        //    {
        //        var range = ws.Range(15, 1, row - 1, 13);

        //        range.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        //        range.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        //        range.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

        //        ws.Range(15, 1, row - 1, 10)
        //            .Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        //        ws.Range(15, 11, row - 1, 13)
        //            .Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
        //    }

        //    ws.Columns(11, 13).Style.Alignment.WrapText = true;
        //    ws.Column(11).Width = 35;
        //    ws.Column(12).Width = 50;
        //    ws.Column(13).Width = 50;

        //    if (row > 15)
        //    {
        //        ws.Rows(15, row - 1).AdjustToContents();
        //    }

        //    ws.SheetView.FreezeRows(14);
        //    ws.Columns(1, 10).AdjustToContents();

        //    using var stream = new MemoryStream();
        //    workbook.SaveAs(stream);
        //    return stream.ToArray();
        //}
    }
}