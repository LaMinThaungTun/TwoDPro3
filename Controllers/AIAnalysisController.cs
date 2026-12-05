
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
            if (request == null || request.ResultGroups == null)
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
                groupCount = request.ResultGroups.Count,
                recordCount = request.ResultGroups.Sum(g => g.Count),
                searchType = request.SearchType,
                searchType2 = request.SearchType2
            });
        }
    }
}
