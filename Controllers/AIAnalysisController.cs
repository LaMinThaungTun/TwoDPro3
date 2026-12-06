
using Microsoft.AspNetCore.Mvc;
using TwoDPro3.Models;

namespace TwoDPro3.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AIAnalysisController : ControllerBase
    {
        [HttpPost("analyze")]
        public IActionResult Analyze([FromBody] AIAnalysisRequest request)
        {
            if (request == null || request.WeekSets == null)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Invalid analysis request."
                });
            }

            return Ok(new
            {
                success = true,
                message = "Data received successfully.",

                weekSetCount = request.WeekSets.Count,

                recordCount = request.WeekSets.Sum(g => g.Count),

                foundIdCount = request.FoundIds?.Count ?? 0
            });
        }
    }
}
