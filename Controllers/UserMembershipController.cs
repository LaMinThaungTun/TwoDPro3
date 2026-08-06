using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TwoDPro3.Data;
using TwoDPro3.Models;

namespace TwoDPro3.Controllers
{
    [ApiController]
    [Route("api/usermembership")]
    public class UserMembershipController : ControllerBase
    {
        private readonly CalendarContext _context;

        public UserMembershipController(CalendarContext context)
        {
            _context = context;
        }

        // GET api/usermembership/status/{userId}
        [HttpGet("status/{userId}")]
        public async Task<IActionResult> GetMembershipStatus(int userId)
        {
            var membership = await _context.UserMemberships
                .Include(um => um.MembershipPlan)
                .Where(um => um.UserId == userId)
                .OrderByDescending(um => um.EndDate)
                .FirstOrDefaultAsync();

            if (membership == null)
            {
                return Ok(new
                {
                    IsActive = false,
                    PlanName = "No membership",
                    EndDate = (DateTime?)null
                });
            }


            bool isActive = membership.EndDate >= DateTime.UtcNow.Date;


            // Optional: sync database
            if (membership.IsActive != isActive)
            {
                membership.IsActive = isActive;
                await _context.SaveChangesAsync();
            }


            return Ok(new
            {
                IsActive = isActive,
                PlanName = membership.MembershipPlan.Name,
                EndDate = membership.EndDate
            });
        }
    }
}
