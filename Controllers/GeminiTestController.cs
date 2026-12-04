
using Microsoft.AspNetCore.Mvc;
using Google.GenAI;

namespace TwoDPro3.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class GeminiTestController : ControllerBase
    {
        [HttpGet("test")]
        public async Task<IActionResult> TestGemini()
        {
            var apiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY");

            if (string.IsNullOrWhiteSpace(apiKey))
            {
                return StatusCode(500, "GEMINI_API_KEY is missing.");
            }

            try
            {
                var client = new Client(apiKey: apiKey);

                var response = await client.Models.GenerateContentAsync(
                    model: "gemini-3.5-flash-lite",
                    contents: "Explain briefly what artificial intelligence is."
                );

                var result = response.Candidates?
                    .FirstOrDefault()?
                    .Content?
                    .Parts?
                    .FirstOrDefault()?
                    .Text;

                return Ok(new
                {
                    success = true,
                    message = result
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    error = ex.Message
                });
            }
        }
    }
}
