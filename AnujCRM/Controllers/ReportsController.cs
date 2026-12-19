using AnujCRM.Data;
using AnujCRM.DTOs;
using AnujCRM.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AnujCRM.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ReportsController : ControllerBase
    {
        private readonly ReportService _reportService;
        private readonly AppDbContext _context;
        public ReportsController(ReportService reportService, AppDbContext context)
        {
            _reportService = reportService;
            _context = context;
        }
        [HttpPost("generate")]
        public async Task<IActionResult> Generate([FromBody] ReportFilterDto filter)
        {
            if (filter == null)
                return BadRequest("Invalid request.");
            if (filter.FromDate > filter.ToDate)
                return BadRequest("From Date cannot be greater than To Date.");
            var report = await _reportService.GenerateReportAsync(filter);
            return Ok(report);
        }

        [HttpGet("export/excel")]
        public async Task<IActionResult> ExportExcel(int? userId,int? companyId,DateTime fromDate,DateTime toDate)
        {
            var file = await _reportService.ExportExcelAsync(userId, companyId, fromDate, toDate);
            string fileName = "AllUsers_Activity_Report.xlsx";

            if (userId.HasValue)
            {
                var userName = await _context.Users
                    .Where(u => u.Id == userId.Value)
                    .Select(u => u.Name)
                    .FirstOrDefaultAsync();

                if (!string.IsNullOrWhiteSpace(userName))
                {
                    userName = userName.Replace(" ", "");
                    fileName = $"{userName}_Activity_Report.xlsx";
                }
            }

            return File(file,"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",fileName);
        }

        [HttpGet("export/pdf")]
        public async Task<IActionResult> ExportPdf(int? userId,int? companyId,DateTime fromDate,DateTime toDate)
        {
            var file = await _reportService.ExportPdfAsync(userId, companyId, fromDate, toDate);

            string fileName = "AllUsers_Activity_Report.pdf";

            if (userId.HasValue)
            {
                var userName = await _context.Users
                    .Where(x => x.Id == userId.Value)
                    .Select(x => x.Name)
                    .FirstOrDefaultAsync();

                if (!string.IsNullOrWhiteSpace(userName))
                    fileName = $"{userName.Replace(" ", "")}_Activity_Report.pdf";
            }

            return File(file, "application/pdf", fileName);
        }
    }
}