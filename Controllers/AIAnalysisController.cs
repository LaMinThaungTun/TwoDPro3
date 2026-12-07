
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

            var results = new List<object>();

            foreach (var foundId in request.FoundIds ?? new List<string>())
            {
                string idText = foundId.Trim();

                string suffix = idText.EndsWith("AM", StringComparison.OrdinalIgnoreCase)
                    ? "AM"
                    : idText.EndsWith("PM", StringComparison.OrdinalIgnoreCase)
                        ? "PM"
                        : "";

                if (suffix == "")
                    continue;

                string numberText = idText.Substring(0, idText.Length - 2);

                if (!int.TryParse(numberText, out int calendarId))
                    continue;

                for (int i = 0; i < request.WeekSets.Count; i++)
                {
                    var records = request.WeekSets[i]
                        .OrderBy(x => x.Id)
                        .ToList();

                    int foundIndex = records.FindIndex(
                        x => x.Id == calendarId);

                    if (foundIndex < 0)
                        continue;

                    var foundRecord = records[foundIndex];

                    var allDayBreaks = FindSolidBreaks(
                        records, foundIndex, suffix, true);

                    var dayTimeBreaks = FindSolidBreaks(
                        records, foundIndex, suffix, false);

                    results.Add(new
                    {
                        foundId = foundId,
                        weekSetIndex = i,
                        foundDay = foundRecord.Days,
                        allDaySolidBreaks = allDayBreaks,
                        dayTimeSolidBreaks = dayTimeBreaks
                    });
                }
            }

            return Ok(new
            {
                success = true,
                message = "Solid Break analysis completed.",
                weekSetCount = request.WeekSets.Count,
                foundIdCount = request.FoundIds?.Count ?? 0,
                resultCount = results.Count,
                results = results
            });
        }

        private static List<int> FindSolidBreaks(
            List<TwoDPro3.Models.Calendar> records,
            int foundIndex,
            string foundTime,
            bool includeFoundSlot)
        {
            var commonBreaks = new HashSet<int>();

            bool firstSlot = true;
            bool started = false;
            bool finished = false;

            foreach (var record in records.Skip(foundIndex))
            {
                if (finished)
                    break;

                string day = record.Days?.Trim() ?? "";

                if (day == "")
                    continue;

                bool isFriday = day.Equals(
                    "Friday",
                    StringComparison.OrdinalIgnoreCase);

                bool includeAm = true;

                if (firstSlot)
                {
                    includeAm = includeFoundSlot && foundTime == "AM";
                }

                if (includeAm)
                {
                    if (!AddBreak(record.AmBreak, commonBreaks, ref started))
                        return new List<int>();
                }

                bool includePm = true;

                if (firstSlot && foundTime == "PM")
                {
                    includePm = includeFoundSlot;
                }

                if (includePm)
                {
                    if (!AddBreak(record.PmBreak, commonBreaks, ref started))
                        return new List<int>();
                }

                if (isFriday)
                    finished = true;

                firstSlot = false;
            }

            return started
                ? commonBreaks.OrderBy(x => x).ToList()
                : new List<int>();
        }

        private static bool AddBreak(
            string? breakValue,
            HashSet<int> commonBreaks,
            ref bool started)
        {
            if (!int.TryParse(breakValue?.Trim(), out int value))
                return false;

            if (!started)
            {
                commonBreaks.Add(value);
                started = true;
            }
            else
            {
                commonBreaks.IntersectWith(new[] { value });
            }

            return commonBreaks.Count > 0;
        }
    }
}
