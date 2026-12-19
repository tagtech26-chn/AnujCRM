using AnujCRM.DTOs;
using AnujCRM.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AnujCRM.Controllers
{
    [ApiController, Route("api/companies"), Authorize]
    public class CompaniesController : ControllerBase
    {
        private readonly ICompanyService _svc;
        public CompaniesController(ICompanyService svc)
        {
            _svc = svc;
        }

        // ─── GET ALL (ROLE BASED) ─────────────────────────────
        [HttpGet]
        public async Task<IActionResult> GetAll(string? search, int page = 1, int pageSize = 10)
        {
            try
            {
                var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
                var role = User.FindFirst(ClaimTypes.Role)!.Value;

                var result = await _svc.GetAllAsync(userId, role, search, page, pageSize);

                return Ok(result);
            }
            catch
            {
                return BadRequest(new { error = "Failed to load companies" });
            }
        }

        // ─── GET BY ID ───────────────────────────────────────
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var result = await _svc.GetByIdAsync(id);
            return result == null ? NotFound() : Ok(result);
        }

        // ─── CREATE ──────────────────────────────────────────
        [HttpPost]
        public async Task<IActionResult> Create(CreateCompanyDto dto)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            var newDto = dto with { CreatedBy = userId };

            var result = await _svc.CreateAsync(newDto);

            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }

        // ─── UPDATE ──────────────────────────────────────────
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, CreateCompanyDto dto)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            var newDto = dto with { UpdatedBy = userId };

            var result = await _svc.UpdateAsync(id, newDto, userId);

            return result == null ? NotFound() : Ok(result);
        }

        // ─── DELETE ──────────────────────────────────────────
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var role = User.FindFirst(ClaimTypes.Role)!.Value;

            var success = await _svc.DeleteAsync(id, userId, role);

            return success ? NoContent() : NotFound();
        }
    }
}