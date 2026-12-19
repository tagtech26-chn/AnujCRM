using AnujCRM.DTOs;
using AnujCRM.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AnujCRM.Controllers
{
    [ApiController, Route("api/contacts"), Authorize]
    public class ContactsController : ControllerBase
    {
        private readonly IContactService _svc;
        public ContactsController(IContactService svc) => _svc = svc;
        private int UserId => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        private string Role => User.FindFirst(ClaimTypes.Role)!.Value;

        // ─── GET ALL (ROLE BASED) ─────────────────────────
        [HttpGet]
        public async Task<IActionResult> GetAll(string? search, string? status, int page = 1, int pageSize = 10)
        {
            var result = await _svc.GetAllAsync(UserId, Role, search, status, page, pageSize);
            return Ok(result);
        }

        // ─── GET BY ID ────────────────────────────────────
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var result = await _svc.GetByIdAsync(id);
            return result == null ? NotFound() : Ok(result);
        }

        // ─── CREATE ───────────────────────────────────────
        [HttpPost]
        public async Task<IActionResult> Create(CreateContactDto dto)
        {
            var created = await _svc.CreateAsync(dto, UserId);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        // ─── UPDATE ───────────────────────────────────────
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, CreateContactDto dto)
        {
            try
            {
                var updated = await _svc.UpdateAsync(id, dto, UserId, Role);
                return updated == null ? NotFound() : Ok(updated);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
        }

        // ─── DELETE ───────────────────────────────────────
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var success = await _svc.DeleteAsync(id, UserId, Role);
                return success ? NoContent() : NotFound();
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
        }
    }
}