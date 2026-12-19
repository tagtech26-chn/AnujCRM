using AnujCRM.DTOs;
using AnujCRM.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AnujCRM.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _svc;

        public AuthController(IAuthService svc)
        {
            _svc = svc;
        }

        // ─── LOGIN ────────────────────────────────────────────────────────────
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginDto dto)
        {
            var result = await _svc.LoginAsync(dto);

            if (result == null)
                return Unauthorized(new { message = "Invalid credentials or inactive user." });

            return Ok(result);
        }

        // ─── REGISTER ─────────────────────────────────────────────────────────
        [HttpPost("register")]
        [Authorize]
        public async Task<IActionResult> Register([FromBody] RegisterDto dto)
        {
            if (dto == null)
                return BadRequest(new { message = "Invalid registration data." });

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);

            if (userIdClaim == null || string.IsNullOrEmpty(userIdClaim.Value))
                return Unauthorized(new { message = "User identity not found." });

            if (!int.TryParse(userIdClaim.Value, out int loggedInUserId))
                return Unauthorized(new { message = "Invalid user ID format." });

            try
            {
                var result = await _svc.RegisterAsync(dto, loggedInUserId);
                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { message = ex.Message });
            }
            catch (Exception)
            {
                return StatusCode(500, new { message = "An error occurred while processing your request." });
            }
        }

        // ─── UPDATE USER ──────────────────────────────────────────────────────
        [HttpPut("update/{id}")]
        [Authorize]
        public async Task<IActionResult> UpdateUser(int id, [FromBody] UpdateUserDto dto)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null) return Unauthorized();

            if (!int.TryParse(userIdClaim.Value, out int loggedInUserId))
                return Unauthorized(new { message = "Invalid user ID format." });

            var result = await _svc.UpdateUserAsync(id, dto, loggedInUserId);

            if (result == null)
                return NotFound(new { message = "User not found." });

            return Ok(result);
        }

        // ─── DELETE USER (soft delete) ────────────────────────────────────────
        [HttpDelete("delete/{id}")]
        [Authorize]
        public async Task<IActionResult> DeleteUser(int id)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null) return Unauthorized();

            if (!int.TryParse(userIdClaim.Value, out int loggedInUserId))
                return Unauthorized(new { message = "Invalid user ID format." });

            var success = await _svc.DeleteUserAsync(id, loggedInUserId);

            if (!success)
                return NotFound(new { message = "User not found." });

            return Ok(new { message = "User deleted successfully." });
        }

        // ─── ME ───────────────────────────────────────────────────────────────
        [HttpGet("me")]
        [Authorize]
        public async Task<IActionResult> Me()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null) return Unauthorized();

            int userId = int.Parse(userIdClaim.Value);

            var user = await _svc.GetByIdAsync(userId);

            if (user == null)
                return NotFound();

            return Ok(user);
        }

        // ─── GET ALL USERS ────────────────────────────────────────────────────
        [HttpGet("users")]
        [Authorize]
        public async Task<IActionResult> GetUsers([FromQuery] int pageSize = 100)
        {
            var users = await _svc.GetAllUsersAsync(pageSize);
            return Ok(users);
        }

        // ─── MY CONTACTS ──────────────────────────────────────────────────────
        [HttpGet("my-contacts")]
        [Authorize]
        public async Task<IActionResult> GetMyContacts()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null) return Unauthorized();

            int userId = int.Parse(userIdClaim.Value);

            var contacts = await _svc.GetContactsByUserAsync(userId);
            return Ok(contacts);
        }

        // ─── GENERATE HASH (dev only) ─────────────────────────────────────────
        [HttpGet("generate-hash")]
        public IActionResult GenerateHash()
        
        {
            var hash = BCrypt.Net.BCrypt.HashPassword("admin");
            return Ok(hash);
        }
    }
}

//var hash = BCrypt.Net.BCrypt.HashPassword("SureshDM@123");
//ACPL@12345