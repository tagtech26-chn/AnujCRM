using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using AnujCRM.DTOs;
using AnujCRM.Services;
using System.Security.Claims;

namespace AnujCRM.Controllers
{
    [ApiController]
    [Route("api/calendar")]
    [Authorize]
    public class CalendarController : ControllerBase
    {
        private readonly ICalendarService _svc;
        public CalendarController(ICalendarService svc)
        {
            _svc = svc;
        }
        private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        private string UserRole => User.FindFirstValue(ClaimTypes.Role)!;

        [HttpGet]
        public async Task<IActionResult> GetByMonth(
            [FromQuery] int? year,
            [FromQuery] int? month,
            [FromQuery] int? userId,
            [FromQuery] int? contactId)
        {
            var y = year ?? DateTime.Today.Year;
            var m = month ?? DateTime.Today.Month;
            var data = await _svc.GetByMonthAsync(y, m, UserId, UserRole, userId, contactId);

            return Ok(data);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var result = await _svc.GetByIdAsync(id);
            if (result == null) return NotFound();

            return Ok(result);
        }

        [HttpPost]
        public async Task<IActionResult> Create(CreateCalendarEventDto dto)
        {
            var result = await _svc.CreateAsync(dto, UserId);
            return Ok(result);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, CreateCalendarEventDto dto)
        {
            var result = await _svc.UpdateAsync(id, dto, UserId);
            if (result == null) return NotFound();

            return Ok(result);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var success = await _svc.DeleteAsync(id, UserId);
            if (!success) return NotFound();

            return NoContent();
        }
    }
}