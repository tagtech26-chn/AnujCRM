using AnujCRM.Data;
using AnujCRM.DTOs;
using Microsoft.EntityFrameworkCore;
using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace AnujCRM.Services
{
    public class ReportService
    {
        private readonly AppDbContext _context;

        public ReportService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<ActivityReportDto>> GenerateReportAsync(ReportFilterDto filter)
        {
            var deals = await _context.Deals
                .Include(d => d.Company)
                .Include(d => d.Owner)
                .Include(d => d.Contact)
                .Where(d => !filter.CompanyId.HasValue || d.CompanyId == filter.CompanyId)
                .Select(d => new ActivityBaseDto
                {
                    DealId = d.Id,
                    CalendarEventId = null,
                    OwnerOrCreatorId = d.OwnerId,
                    ActivityDate = d.CreatedAt,
                    Module = "Deal",
                    OwnerOrCreatorName = d.Owner != null ? d.Owner.Name : "",
                    CompanyName = d.Company != null ? d.Company.Name : "",
                    ContactName = d.Contact != null ? d.Contact.Name : "",
                    Title = d.Title,
                    CompanyAddress = d.Company != null
                        ? (d.Company.Address + ", " + d.Company.City + ", " + d.Company.State + " - " + d.Company.Pincode)
                        : ""
                })
                .ToListAsync();

            var calendarEvents = await _context.CalendarEvents
                .Include(c => c.CreatedBy)
                .Include(c => c.Deal)
                    .ThenInclude(d => d.Company)
                .Include(c => c.Deal)
                    .ThenInclude(d => d.Contact)
                .Where(c => !filter.CompanyId.HasValue ||
                            (c.Deal != null && c.Deal.CompanyId == filter.CompanyId))
                .Select(c => new ActivityBaseDto
                {
                    DealId = null,
                    CalendarEventId = c.Id,
                    OwnerOrCreatorId = c.CreatedById,
                    ActivityDate = c.Date,
                    Module = "Calendar",
                    OwnerOrCreatorName = c.CreatedBy != null ? c.CreatedBy.Name : "",
                    CompanyName = c.Deal != null && c.Deal.Company != null ? c.Deal.Company.Name : "",
                    ContactName = c.Deal != null && c.Deal.Contact != null ? c.Deal.Contact.Name : "",
                    Title = c.Title,
                    CompanyAddress = c.Deal != null && c.Deal.Company != null
                        ? (c.Deal.Company.Address + ", " + c.Deal.Company.City + ", " + c.Deal.Company.State + " - " + c.Deal.Company.Pincode)
                        : ""
                })
                .ToListAsync();

            var baseActivities = new List<ActivityBaseDto>();
            baseActivities.AddRange(deals);
            baseActivities.AddRange(calendarEvents);

            if (baseActivities.Count == 0)
                return new List<ActivityReportDto>();

            var dealIds = baseActivities.Where(b => b.DealId.HasValue).Select(b => b.DealId!.Value).ToList();
            var eventIds = baseActivities.Where(b => b.CalendarEventId.HasValue).Select(b => b.CalendarEventId!.Value).ToList();

            var allVisits = await _context.ActivityVisits
                .Include(v => v.User)
                .Where(v =>
                    (v.DealId.HasValue && dealIds.Contains(v.DealId.Value)) ||
                    (v.CalendarEventId.HasValue && eventIds.Contains(v.CalendarEventId.Value)))
                .Select(v => new ActivityVisitLookupDto
                {
                    DealId = v.DealId,
                    CalendarEventId = v.CalendarEventId,
                    UserId = v.UserId,
                    UserName = v.User != null ? v.User.Name : "",
                    CheckInTime = v.CheckInTime,
                    CheckOutTime = v.CheckOutTime,
                    DurationMinutes = v.DurationMinutes,
                    Status = v.Status,
                    CheckInAddress = v.CheckInAddress,
                    CheckOutAddress = v.CheckOutAddress
                })
                .ToListAsync();

            var visitsByDeal = allVisits
                .Where(v => v.DealId.HasValue)
                .GroupBy(v => v.DealId!.Value)
                .ToDictionary(g => g.Key, g => g.ToList());

            var visitsByEvent = allVisits
                .Where(v => v.CalendarEventId.HasValue)
                .GroupBy(v => v.CalendarEventId!.Value)
                .ToDictionary(g => g.Key, g => g.ToList());

            var report = new List<ActivityReportDto>();

            foreach (var b in baseActivities)
            {
                List<ActivityVisitLookupDto> allVisitsForEntity = b.DealId.HasValue
                    ? (visitsByDeal.TryGetValue(b.DealId.Value, out var dv) ? dv : new())
                    : (visitsByEvent.TryGetValue(b.CalendarEventId!.Value, out var ev) ? ev : new());

                var qualifyingVisits = allVisitsForEntity.Where(v =>
                    (!filter.UserId.HasValue || v.UserId == filter.UserId) &&
                    IsWithinRange(v.CheckInTime, filter.FromDate, filter.ToDate)
                ).ToList();

                if (qualifyingVisits.Count > 0)
                {
                    foreach (var v in qualifyingVisits)
                    {
                        report.Add(new ActivityReportDto
                        {
                            ActivityDate = v.CheckInTime ?? b.ActivityDate,
                            Module = b.Module,
                            UserName = v.UserName,
                            CompanyName = b.CompanyName,
                            ContactName = b.ContactName,
                            Title = b.Title,
                            Status = v.Status ?? "Completed",
                            CheckInTime = v.CheckInTime,
                            CheckOutTime = v.CheckOutTime,
                            DurationMinutes = v.DurationMinutes,
                            CompanyAddress = b.CompanyAddress,
                            CheckInAddress = v.CheckInAddress ?? "",
                            CheckOutAddress = v.CheckOutAddress ?? ""
                        });
                    }
                }
                else if (allVisitsForEntity.Count == 0)
                {
                    bool ownerMatchesUserFilter = !filter.UserId.HasValue || b.OwnerOrCreatorId == filter.UserId;
                    bool dateMatches = b.ActivityDate.Date >= filter.FromDate.Date && b.ActivityDate.Date <= filter.ToDate.Date;

                    if (ownerMatchesUserFilter && dateMatches)
                    {
                        report.Add(new ActivityReportDto
                        {
                            ActivityDate = b.ActivityDate,
                            Module = b.Module,
                            UserName = b.OwnerOrCreatorName,
                            CompanyName = b.CompanyName,
                            ContactName = b.ContactName,
                            Title = b.Title,
                            Status = "Not Started",
                            CheckInTime = null,
                            CheckOutTime = null,
                            DurationMinutes = null,
                            CompanyAddress = b.CompanyAddress,
                            CheckInAddress = "",
                            CheckOutAddress = ""
                        });
                    }
                }
            }

            return report
                .OrderByDescending(x => x.ActivityDate)
                .ToList();
        }

        private static bool IsWithinRange(DateTime? checkIn, DateTime from, DateTime to)
        {
            if (!checkIn.HasValue) return false;
            return checkIn.Value.Date >= from.Date && checkIn.Value.Date <= to.Date;
        }

        //───────────────────────── Export Excel ─────────────────────────
        public async Task<byte[]> ExportExcelAsync(int? userId, int? companyId, DateTime fromDate, DateTime toDate)
        {
            fromDate = fromDate.Date;
            toDate = toDate.Date.AddDays(1).AddTicks(-1);

            var filter = new ReportFilterDto
            {
                UserId = userId,
                CompanyId = companyId,
                FromDate = fromDate,
                ToDate = toDate
            };

            var rows = await GenerateReportAsync(filter);

            string employeeName = "All Users";
            if (userId.HasValue)
            {
                var employee = await _context.Users
                    .Where(u => u.Id == userId.Value)
                    .Select(u => new { u.Name })
                    .FirstOrDefaultAsync();
                employeeName = employee?.Name ?? "Unknown User";
            }

            var templatePath = Path.Combine(
                Directory.GetCurrentDirectory(),
                "Templates",
                "ANUJCRM_ActivityVisit_Report.xlsx");

            using var workbook = new XLWorkbook(templatePath);
            var ws = workbook.Worksheet(1);

            ws.Cell("B4").Value = employeeName;
            ws.Cell("B5").Value = $"{fromDate:dd-MM-yyyy} To {toDate:dd-MM-yyyy}";
            ws.Cell("B6").Value = DateTime.Now.ToString("dd-MM-yyyy HH:mm");
            ws.Cell("B7").Value = rows.Count;
            ws.Cell("B8").Value = rows.Count(x => x.Module == "Deal");
            ws.Cell("B9").Value = rows.Count(x => x.Module == "Calendar");
            ws.Cell("B10").Value = rows.Count(x => x.Status == "Completed");
            ws.Cell("B11").Value = rows.Count(x => x.Status != "Completed");

            int row = 15;
            int sno = 1;

            foreach (var item in rows.OrderBy(x => x.ActivityDate))
            {
                string durationText = "";

                if (item.CheckInTime.HasValue && item.CheckOutTime.HasValue)
                {
                    TimeSpan duration = item.CheckOutTime.Value - item.CheckInTime.Value;

                    if (duration.TotalHours >= 1)
                        durationText = $"{(int)duration.TotalHours} hr {duration.Minutes} min {duration.Seconds} sec";
                    else if (duration.TotalMinutes >= 1)
                        durationText = duration.Seconds == 0
                            ? $"{(int)duration.TotalMinutes} min"
                            : $"{(int)duration.TotalMinutes} min {duration.Seconds} sec";
                    else
                        durationText = $"{duration.Seconds} sec";
                }

                ws.Cell(row, 1).Value = sno++;
                ws.Cell(row, 2).Value = item.UserName;
                ws.Cell(row, 3).Value = item.CompanyName;
                ws.Cell(row, 4).Value = item.ContactName;
                ws.Cell(row, 5).Value = item.Module == "Deal" ? "Deal Visit" : "Calendar Event";
                ws.Cell(row, 6).Value = item.Title;
                ws.Cell(row, 7).Value = item.CheckInTime?.ToString("dd-MM-yyyy HH:mm") ?? "—";
                ws.Cell(row, 8).Value = item.CheckOutTime?.ToString("dd-MM-yyyy HH:mm") ?? "—";
                ws.Cell(row, 9).Value = durationText == "" ? "—" : durationText;
                ws.Cell(row, 10).Value = item.Status;
                ws.Cell(row, 11).Value = item.CompanyAddress;
                ws.Cell(row, 12).Value = item.CheckInAddress;
                ws.Cell(row, 13).Value = item.CheckOutAddress;

                row++;
            }

            if (row > 15)
            {
                var range = ws.Range(15, 1, row - 1, 13);

                range.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                range.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
                range.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

                ws.Range(15, 1, row - 1, 10)
                    .Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                ws.Range(15, 11, row - 1, 13)
                    .Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
            }

            ws.Columns(11, 13).Style.Alignment.WrapText = true;
            ws.Column(11).Width = 35;
            ws.Column(12).Width = 50;
            ws.Column(13).Width = 50;

            if (row > 15)
            {
                ws.Rows(15, row - 1).AdjustToContents();
            }

            ws.SheetView.FreezeRows(14);
            ws.Columns(1, 10).AdjustToContents();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        //───────────────────────── Export PDF ─────────────────────────
        public async Task<byte[]> ExportPdfAsync(int? userId, int? companyId, DateTime fromDate, DateTime toDate)
        {
            fromDate = fromDate.Date;
            toDate = toDate.Date.AddDays(1).AddTicks(-1);

            var filter = new ReportFilterDto
            {
                UserId = userId,
                CompanyId = companyId,
                FromDate = fromDate,
                ToDate = toDate
            };

            var rows = await GenerateReportAsync(filter);

            string employeeName = "All Users";

            if (userId.HasValue)
            {
                var employee = await _context.Users
                    .Where(x => x.Id == userId.Value)
                    .Select(x => x.Name)
                    .FirstOrDefaultAsync();

                employeeName = employee ?? "Unknown User";
            }

            QuestPDF.Settings.License = LicenseType.Community;

            var navy = "#1F3864";

            return Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4.Landscape());
                    page.Margin(20);
                    page.DefaultTextStyle(x => x.FontSize(9));

                    page.Header().Column(col =>
                    {
                        // Title bar
                        col.Item().Background(navy).Padding(8).Column(titleCol =>
                        {
                            titleCol.Item().AlignCenter().Text("ANUJ CRM")
                                .FontSize(18)
                                .Bold()
                                .FontColor(Colors.White);

                            titleCol.Item().AlignCenter().Text("Activity Visit Report")
                                .FontSize(12)
                                .SemiBold()
                                .FontColor(Colors.White);
                        });

                        col.Item().PaddingTop(8);

                        // Summary block (mirrors Excel B4:B11)
                        col.Item().Border(1).Padding(6).Column(sumCol =>
                        {
                            void SummaryRow(string label, string value)
                            {
                                sumCol.Item().Row(r =>
                                {
                                    r.ConstantItem(140).Text(label).Bold();
                                    r.RelativeItem().Text(value);
                                });
                            }

                            SummaryRow("Employee Name", employeeName);
                            SummaryRow("Report Period", $"{fromDate:dd-MM-yyyy} To {toDate:dd-MM-yyyy}");
                            SummaryRow("Generated On", DateTime.Now.ToString("dd-MM-yyyy HH:mm"));
                            SummaryRow("Total Visits", rows.Count.ToString());
                            SummaryRow("Deal Visits", rows.Count(x => x.Module == "Deal").ToString());
                            SummaryRow("Calendar Visits", rows.Count(x => x.Module == "Calendar").ToString());
                            SummaryRow("Completed", rows.Count(x => x.Status == "Completed").ToString());
                            SummaryRow("Pending", rows.Count(x => x.Status != "Completed").ToString());
                        });

                        col.Item().PaddingTop(8);
                    });

                    page.Content().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.ConstantColumn(28);   // S.No
                            columns.RelativeColumn(1);    // User
                            columns.RelativeColumn(1.2f); // Company
                            columns.RelativeColumn(1);    // Contact
                            columns.RelativeColumn(1);    // Module
                            columns.RelativeColumn(1.2f); // Title
                            columns.RelativeColumn(1.3f); // Check In
                            columns.RelativeColumn(1.3f); // Check Out
                            columns.RelativeColumn(1);    // Duration
                            columns.RelativeColumn(0.9f); // Status
                            columns.RelativeColumn(2f);   // Company Address
                            columns.RelativeColumn(2.2f); // Check-In Address
                            columns.RelativeColumn(2.2f); // Check-Out Address
                        });

                        table.Header(header =>
                        {
                            void HeaderCell(string text)
                            {
                                header.Cell()
                                    .Background(navy)
                                    .Border(1)
                                    .Padding(4)
                                    .Text(text)
                                    .Bold()
                                    .FontSize(8.5f)
                                    .FontColor(Colors.White);
                            }

                            HeaderCell("S.No");
                            HeaderCell("Employee");
                            HeaderCell("Company");
                            HeaderCell("Contact");
                            HeaderCell("Activity");
                            HeaderCell("Title");
                            HeaderCell("Check In");
                            HeaderCell("Check Out");
                            HeaderCell("Duration");
                            HeaderCell("Status");
                            HeaderCell("Company Address");
                            HeaderCell("Check-In Address");
                            HeaderCell("Check-Out Address");
                        });

                        int sno = 1;

                        foreach (var item in rows.OrderBy(x => x.ActivityDate))
                        {
                            string durationText = "—";

                            if (item.CheckInTime.HasValue && item.CheckOutTime.HasValue)
                            {
                                var ts = item.CheckOutTime.Value - item.CheckInTime.Value;

                                if (ts.TotalHours >= 1)
                                    durationText = $"{(int)ts.TotalHours} hr {ts.Minutes} min {ts.Seconds} sec";
                                else if (ts.TotalMinutes >= 1)
                                    durationText = ts.Seconds == 0
                                        ? $"{(int)ts.TotalMinutes} min"
                                        : $"{(int)ts.TotalMinutes} min {ts.Seconds} sec";
                                else
                                    durationText = $"{ts.Seconds} sec";
                            }

                            void Cell(string value, bool left = false)
                            {
                                var cell = table.Cell()
                                    .Border(1)
                                    .Padding(3)
                                    .Text(value ?? "");

                                cell.FontSize(8);
                            }

                            Cell(sno++.ToString());
                            Cell(item.UserName);
                            Cell(item.CompanyName);
                            Cell(item.ContactName);
                            Cell(item.Module == "Deal" ? "Deal Visit" : "Calendar Event");
                            Cell(item.Title);
                            Cell(item.CheckInTime?.ToString("dd-MM-yyyy HH:mm") ?? "—");
                            Cell(item.CheckOutTime?.ToString("dd-MM-yyyy HH:mm") ?? "—");
                            Cell(durationText);
                            Cell(item.Status);
                            Cell(item.CompanyAddress);
                            Cell(item.CheckInAddress);
                            Cell(item.CheckOutAddress);
                        }
                    });

                    page.Footer()
                        .AlignCenter()
                        .Text(x =>
                        {
                            x.Span("Page ");
                            x.CurrentPageNumber();
                            x.Span(" of ");
                            x.TotalPages();
                        });
                });
            }).GeneratePdf();
        }
    }
}