using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using AnujCRM.DTOs;
using AnujCRM.Services;
using System.Security.Claims;

namespace AnujCRM.Controllers
{
    [ApiController]
    [Route("api/tasks")]
    [Authorize]
    public class TasksController : ControllerBase
    {
        private readonly ITaskService _svc;

        public TasksController(ITaskService svc)
        {
            _svc = svc;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll(string? search,string? status,string? priority,int page = 1,int pageSize = 10)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(userIdClaim, out int userId))
                return Unauthorized("Invalid token");

            var role = User.FindFirst(ClaimTypes.Role)?.Value ?? "User";
            var result = await _svc.GetAllAsync(search,status,priority,page,pageSize,userId,role);

            return Ok(result);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var result = await _svc.GetByIdAsync(id);

            if (result == null)
                return NotFound();

            return Ok(result);
        }

        [HttpPost]
        public async Task<IActionResult> Create(CreateTaskDto dto)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(userIdClaim, out int userId))
                return Unauthorized("Invalid token");

            var result = await _svc.CreateAsync(dto, userId);

            return Ok(result);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, CreateTaskDto dto)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(userIdClaim, out int userId))
                return Unauthorized("Invalid token");

            var role = User.FindFirst(ClaimTypes.Role)?.Value ?? "User";

            var result = await _svc.UpdateAsync(id, dto, userId, role);

            if (result == null)
                return NotFound("Task not found or you do not have permission to edit this task.");

            return Ok(result);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(userIdClaim, out int userId))
                return Unauthorized("Invalid token");

            var role = User.FindFirst(ClaimTypes.Role)?.Value ?? "User";

            var result = await _svc.DeleteAsync(id, userId, role);

            return result
                ? NoContent()
                : NotFound("Task not found or you do not have permission to delete this task.");
        }

        [HttpPatch("{id}/toggle")]
        public async Task<IActionResult> Toggle(int id, [FromBody] string? remarks)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(userIdClaim, out int userId))
                return Unauthorized("Invalid token");

            var role = User.FindFirst(ClaimTypes.Role)?.Value ?? "User";
            var result = await _svc.ToggleCompleteAsync(id, remarks, userId, role);

            if (result == null)
                return NotFound("Task not found or you do not have permission to toggle this task.");

            return Ok(result);
        }
    }
}