using AnujCRM.DTOs;
using AnujCRM.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Globalization;
using System.Text.Json;
using System.Security.Claims;

namespace AnujCRM.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ActivityVisitsController : ControllerBase
    {
        //private readonly IActivityVisitService _service;
        //private readonly ILogger<ActivityVisitsController> _logger;

        //public ActivityVisitsController(IActivityVisitService service, ILogger<ActivityVisitsController> logger)
        //{
        //    _service = service;
        //    _logger = logger;
        //}

        private readonly IActivityVisitService _service;
        private readonly ILogger<ActivityVisitsController> _logger;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;

        public ActivityVisitsController(IActivityVisitService service, ILogger<ActivityVisitsController> logger, IHttpClientFactory httpClientFactory, IConfiguration configuration)
        {
            _service = service;
            _logger = logger;
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
        }

        [Authorize]
        [HttpPost("checkin")]
        public async Task<IActionResult> CheckIn([FromBody] CreateCheckInDto dto)
        {
            try
            {
                //if (!ModelState.IsValid) return BadRequest(ModelState);
                //var result = await _service.CheckInAsync(dto);
                //return Ok(result);

                if (!ModelState.IsValid)
                    return BadRequest(ModelState);

                var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);

                if (!int.TryParse(userIdClaim, out int loggedInUserId))
                    return Unauthorized(new { message = "Invalid user session." });

                dto = dto with
                {
                    UserId = loggedInUserId,
                    CreatedBy = loggedInUserId
                };

                var result = await _service.CheckInAsync(dto);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "CheckIn API Error");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [Authorize]
        [HttpPost("checkout")]
        public async Task<IActionResult> CheckOut([FromBody] CheckOutDto dto)
        {
            try
            {
                //if (!ModelState.IsValid) return BadRequest(ModelState);
                //var result = await _service.CheckOutAsync(dto);
                //return Ok(result);


                if (!ModelState.IsValid)
                    return BadRequest(ModelState);

                var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);

                if (!int.TryParse(userIdClaim, out int loggedInUserId))
                    return Unauthorized(new { message = "Invalid user session." });

                dto = dto with
                {
                    UserId = loggedInUserId,
                    UpdatedBy = loggedInUserId
                };

                var result = await _service.CheckOutAsync(dto);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "CheckOut API Error");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpGet("event/{calendarEventId}/{userId}")]
        public async Task<IActionResult> GetVisitForEvent(int calendarEventId, int userId)
        {
            try
            {
                var result = await _service.GetVisitAsync(calendarEventId, userId);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GetVisit API Error");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpGet("deal/{dealId}/{userId}")]
        public async Task<IActionResult> GetVisitForDeal(int dealId, int userId)
        {
            try
            {
                var result = await _service.GetVisitForDealAsync(dealId, userId);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GetDealVisit API Error");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        //[HttpGet("address")]
        //public async Task<IActionResult> GetAddress(decimal lat, decimal lng)
        //{
        //    using var client = new HttpClient();
        //    client.DefaultRequestHeaders.UserAgent.ParseAdd("AnujCRM");
        //    var url = $"https://nominatim.openstreetmap.org/reverse?format=json&lat={lat}&lon={lng}";
        //    var response = await client.GetStringAsync(url);
        //    return Content(response, "application/json");
        //}

        [Authorize]
        [HttpGet("address")]
        public async Task<IActionResult> GetAddress([FromQuery] decimal? lat,[FromQuery] decimal? lng,CancellationToken cancellationToken)
        {
            try
            {
                if (!lat.HasValue || !lng.HasValue || lat.Value < -90 || lat.Value > 90 || lng.Value < -180 || lng.Value > 180)
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Invalid GPS coordinates."
                    });
                }

                var apiKey = _configuration["Geoapify:ApiKey"];

                if (string.IsNullOrWhiteSpace(apiKey))
                {
                    _logger.LogError("Geoapify API key is missing.");

                    return StatusCode(503, new
                    {
                        success = false,
                        message = "Address service is not configured."
                    });
                }

                var client = _httpClientFactory.CreateClient("Geoapify");

                var latitude = lat.Value.ToString(CultureInfo.InvariantCulture);

                var longitude = lng.Value.ToString(CultureInfo.InvariantCulture);

                var url = "v1/geocode/reverse" +
                          $"?lat={latitude}" +
                          $"&lon={longitude}" +
                          "&lang=en" +
                          "&limit=1" +
                          "&format=geojson" +
                          $"&apiKey={Uri.EscapeDataString(apiKey)}";

                using var response = await client.GetAsync(url, cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning(
                        "Geoapify request failed. HTTP status: {StatusCode}",
                        (int)response.StatusCode);

                    return StatusCode(502, new
                    {
                        success = false,
                        message = "Unable to retrieve address. Please try again."
                    });
                }

                var content = await response.Content.ReadAsStringAsync(cancellationToken);

                if (string.IsNullOrWhiteSpace(content))
                {
                    return StatusCode(502, new
                    {
                        success = false,
                        message = "Empty address service response."
                    });
                }

                using var document = JsonDocument.Parse(content);

                var root = document.RootElement;

                if (root.ValueKind == JsonValueKind.Object &&
                    root.TryGetProperty("features", out var features) &&
                    features.ValueKind == JsonValueKind.Array &&
                    features.GetArrayLength() > 0 &&
                    features[0].ValueKind == JsonValueKind.Object &&
                    features[0].TryGetProperty("properties", out var properties) &&
                    properties.ValueKind == JsonValueKind.Object &&
                    properties.TryGetProperty("formatted", out var formatted) &&
                    formatted.ValueKind == JsonValueKind.String)
                {
                    var address = formatted.GetString()?.Trim();

                    if (!string.IsNullOrWhiteSpace(address))
                    {
                        return Ok(new
                        {
                            success = true,
                            display_name = address,
                            latitude = lat.Value,
                            longitude = lng.Value
                        });
                    }
                }

                return NotFound(new
                {
                    success = false,
                    message = "No address found for this location."
                });
            }
            catch (OperationCanceledException)
                when (!cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning("Geoapify request timed out.");

                return StatusCode(504, new
                {
                    success = false,
                    message = "Address request timed out. Please retry."
                });
            }
            catch (HttpRequestException)
            {
                _logger.LogError("Geoapify connection failed.");

                return StatusCode(503, new
                {
                    success = false,
                    message = "Address service unavailable."
                });
            }
            catch (JsonException)
            {
                _logger.LogError("Invalid Geoapify JSON response.");

                return StatusCode(502, new
                {
                    success = false,
                    message = "Invalid address service response."
                });
            }
        }

        //[HttpGet("export")]
        //public async Task<IActionResult> ExportExcel(int userId,DateTime fromDate,DateTime toDate)
        //{
        //    var file = await _service.ExportExcelAsync(userId,fromDate,toDate);

        //    return File(file,
        //        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        //        $"Activity_Report_{DateTime.Now:yyyyMMdd}.xlsx");
        //}
    }
}