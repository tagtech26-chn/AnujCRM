using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using AnujCRM.DTOs;
using AnujCRM.Services;

namespace AnujCRM.Controllers
{
    [ApiController, Route("api/deals"), Authorize]
    public class DealsController : ControllerBase
    {
        private readonly IDealService _svc;
        public DealsController(IDealService svc) => _svc = svc;

        [HttpGet]
        public async Task<IActionResult> GetAll(string? search, string? stage, int page = 1, int pageSize = 20)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            var role = User.FindFirst(ClaimTypes.Role)!.Value;

            return Ok(await _svc.GetAllAsync(userId, role, search, stage, page, pageSize));
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var result = await _svc.GetByIdAsync(id);

            return result == null ? NotFound() : Ok(result);
        }

        [HttpPost]
        public async Task<IActionResult> Create(CreateDealDto dto)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            try
            {
                var created = await _svc.CreateAsync(dto, userId);

                return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
            }
            catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, CreateDealDto dto)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            var role = User.FindFirst(ClaimTypes.Role)!.Value;
            try
            {
                var result = await _svc.UpdateAsync(id, dto, userId, role);
                if (result == null) return NotFound();

                return Ok(result);
            }
            catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
        }

        [HttpPatch("{id}/stage")]
        public async Task<IActionResult> UpdateStage(int id, UpdateDealStageDto dto)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            var role = User.FindFirst(ClaimTypes.Role)!.Value;

            var result = await _svc.UpdateStageAsync(id, dto, userId, role);

            if (result == null) return NotFound();

            return Ok(result);
        }

        [HttpGet("calendar")]
        public async Task<IActionResult> GetCalendar(DateTime start, DateTime end,[FromQuery] int? userId,[FromQuery] int? contactId)
        {
            var currentUserId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            var role = User.FindFirst(ClaimTypes.Role)!.Value;

            var data = await _svc.GetDealsForCalendar(start, end,currentUserId, role,userId,contactId);

            return Ok(data);
        }

        [HttpDelete("{id}"), Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
            => await _svc.DeleteAsync(id) ? NoContent() : NotFound();
    }
}