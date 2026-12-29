
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TwoDPro3.Data;

namespace TwoDPro3.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AdminController : ControllerBase
    {
        private readonly CalendarContext _context;

        public AdminController(CalendarContext context)
        {
            _context = context;
        }

        // =====================================
        // ADMIN AUTHENTICATION
        // =====================================

        private async Task<bool> IsValidAdmin(
            string name,
            string password)
        {
            if (string.IsNullOrWhiteSpace(name) ||
                string.IsNullOrEmpty(password))
            {
                return false;
            }

            var admin = await _context.Admins
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Name == name);

            if (admin == null)
                return false;

            return BCrypt.Net.BCrypt.Verify(
                password,
                admin.PwHash);
        }

        // =====================================
        // LOGIN
        // =====================================

        [HttpPost("login")]
        public async Task<IActionResult> Login(
            [FromBody] AdminLoginRequest request)
        {
            bool valid = await IsValidAdmin(
                request.Name,
                request.Password);

            if (!valid)
            {
                return Unauthorized(new
                {
                    message = "Invalid username or password."
                });
            }

            return Ok(new
            {
                message = "Login successful.",
                name = request.Name
            });
        }

        // =====================================
        // FIND NEXT EMPTY FIELD
        // =====================================

        [HttpPost("next-empty")]
        public async Task<IActionResult> GetNextEmpty(
            [FromBody] AdminLoginRequest request)
        {
            bool valid = await IsValidAdmin(
                request.Name,
                request.Password);

            if (!valid)
                return Unauthorized();

            var row = await _context.Table1
                .AsNoTracking()
                .Where(x => x.Am == null || x.Pm == null)
                .OrderBy(x => x.Id)
                .Select(x => new
                {
                    x.Id,
                    x.Years,
                    x.Weeks,
                    x.Days,
                    x.Am,
                    x.Pm
                })
                .FirstOrDefaultAsync();

            if (row == null)
            {
                return NotFound(new
                {
                    message = "No empty field found."
                });
            }

            return Ok(new
            {
                row.Id,
                row.Years,
                row.Weeks,
                row.Days,
                Period = row.Am == null ? "AM" : "PM"
            });
        }

        // =====================================
        // ENTER DATA
        // =====================================

        [HttpPost("enter-data")]
        public async Task<IActionResult> EnterData(
            [FromBody] AdminEnterDataRequest request)
        {
            bool valid = await IsValidAdmin(
                request.Name,
                request.Password);

            if (!valid)
                return Unauthorized();

            string number = request.Number?.Trim() ?? "";

            if (number.Length != 2 ||
                !number.All(char.IsDigit))
            {
                return BadRequest(new
                {
                    message = "Number must contain exactly 2 digits."
                });
            }

            var row = await _context.Table1
                .AsNoTracking()
                .Where(x => x.Am == null || x.Pm == null)
                .OrderBy(x => x.Id)
                .Select(x => new
                {
                    x.Id,
                    x.Am,
                    x.Pm
                })
                .FirstOrDefaultAsync();

            if (row == null)
            {
                return NotFound(new
                {
                    message = "No empty field found."
                });
            }

            int affected;
            string period;

            if (row.Am == null)
            {
                period = "AM";

                affected = await _context.Table1
                    .Where(x =>
                        x.Id == row.Id &&
                        x.Am == null)
                    .ExecuteUpdateAsync(setters =>
                        setters.SetProperty(
                            x => x.Am,
                            number));
            }
            else
            {
                period = "PM";

                affected = await _context.Table1
                    .Where(x =>
                        x.Id == row.Id &&
                        x.Pm == null)
                    .ExecuteUpdateAsync(setters =>
                        setters.SetProperty(
                            x => x.Pm,
                            number));
            }

            if (affected == 0)
            {
                return Conflict(new
                {
                    message = "Field already filled. Please refresh."
                });
            }

            return Ok(new
            {
                message = "Data saved successfully.",
                row.Id,
                Period = period,
                Number = number
            });
        }
    }

    // =====================================
    // REQUEST MODELS
    // =====================================

    public class AdminLoginRequest
    {
        public string Name { get; set; } = string.Empty;

        public string Password { get; set; } = string.Empty;
    }

    public class AdminEnterDataRequest
    {
        public string Name { get; set; } = string.Empty;

        public string Password { get; set; } = string.Empty;

        public string? Number { get; set; }
    }
}
