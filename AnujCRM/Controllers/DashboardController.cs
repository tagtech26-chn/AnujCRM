using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using AnujCRM.Services;
using System.Security.Claims;

namespace AnujCRM.Controllers
{
    [ApiController, Route("api/dashboard"), Authorize]
    public class DashboardController : ControllerBase
    {
        private readonly IDashboardService _svc;
        public DashboardController(IDashboardService svc) => _svc = svc;

        [HttpGet]
        public async Task<IActionResult> GetMetrics()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdClaim, out int userId))
                return Unauthorized("Invalid User Token");

            var role = User.FindFirst(ClaimTypes.Role)?.Value ?? "User";

            return Ok(await _svc.GetMetricsAsync(userId, role));
        }
    }
}