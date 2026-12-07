
using Microsoft.AspNetCore.Mvc;
using TwoDPro3.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace TwoDPro3.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AIAnalysisController : ControllerBase
    {
        private static readonly Dictionary<string, int> DayOrder = new()
        {
            ["Monday"] = 1,
            ["Tuesday"] = 2,
            ["Wednesday"] = 3,
            ["Thursday"] = 4,
            ["Friday"] = 5
        };

        private sealed class FoundOccurrence
        {
            public int RecordId { get; set; }
            public string Period { get; set; } = "";
        }

        private sealed class WeekBucket
        {
            public int Year { get; set; }
            public int Week { get; set; }
            public List<Calendar> Rows { get; set; } = new();
        }

        private sealed class DrawInfo
        {
            public int RecordId { get; set; }
            public string Period { get; set; } = "";
            public string? Break { get; set; }
        }

        [HttpPost("analyze")]
        public IActionResult Analyze([FromBody] AIAnalysisRequest request)
        {
            if (request == null ||
                request.WeekSets == null ||
                request.FoundIds == null)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Invalid analysis request."
                });
            }

            if (request.WeekSets.Count == 0 ||
                request.FoundIds.Count == 0)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "No analysis data found."
                });
            }

            var currentWeekPositions = new List<string>();
            var nextWeekPositions = new List<string>();

            int analyzedCount = 0;

            foreach (var weekSet in request.WeekSets)
            {
                if (weekSet == null || weekSet.Count == 0)
                    continue;

                var weeks = weekSet
                    .GroupBy(c => new { c.Years, c.Weeks })
                    .Select(g => new WeekBucket
                    {
                        Year = g.Key.Years,
                        Week = g.Key.Weeks,
                        Rows = g.ToList()
                    })
                    .OrderBy(w => w.Rows.Min(c => c.Id))
                    .ToList();

                // Four-week group:
                // Index 0 = two weeks before
                // Index 1 = previous week
                // Index 2 = found week
                // Index 3 = next week

                if (weeks.Count < 4)
                    continue;

                var foundWeek = weeks[2];
                var nextWeek = weeks[3];

                var foundIdsInWeek = GetFoundOccurrences(
                    request.FoundIds,
                    foundWeek.Rows);

                if (foundIdsInWeek.Count == 0)
                    continue;

                // Use the first occurrence in the found week.
                var firstFound = foundIdsInWeek
                    .OrderBy(f => f.RecordId)
                    .ThenBy(f => f.Period == "AM" ? 0 : 1)
                    .First();

                var currentDraws = BuildDraws(foundWeek.Rows);

                int foundIndex = currentDraws.FindIndex(d =>
                    d.RecordId == firstFound.RecordId &&
                    d.Period == firstFound.Period);

                if (foundIndex < 0)
                    continue;

                // Start from the next draw after the found result.
                var remainingDraws = currentDraws
                    .Skip(foundIndex + 1)
                    .ToList();

                AddValidBreaks(
                    remainingDraws,
                    currentWeekPositions);

                // Next week: Monday AM through Friday PM.
                var nextWeekDraws = BuildDraws(nextWeek.Rows);

                AddValidBreaks(
                    nextWeekDraws,
                    nextWeekPositions);

                analyzedCount++;
            }

            var solidBreaks = CalculateSolidBreaks(
                currentWeekPositions);

            var nextWeekSolidBreaks = CalculateSolidBreaks(
                nextWeekPositions);

            return Ok(new
            {
                success = true,

                title = request.Title,

                analyzedOccurrenceCount = analyzedCount,

                currentWeek = new
                {
                    checkedPositionCount = currentWeekPositions.Count,
                    solidBreaks = solidBreaks
                },

                nextWeek = new
                {
                    checkedPositionCount = nextWeekPositions.Count,
                    solidBreaks = nextWeekSolidBreaks
                }
            });
        }

        // Read FoundIds such as:
        // "1250AM", "1380PM"
        private static List<FoundOccurrence> GetFoundOccurrences(
            List<string> foundIds,
            List<Calendar> weekRows)
        {
            var rowIds = weekRows
                .Select(c => c.Id)
                .ToHashSet();

            var result = new List<FoundOccurrence>();

            foreach (var value in foundIds)
            {
                if (string.IsNullOrWhiteSpace(value))
                    continue;

                string idText;
                string period;

                if (value.EndsWith("AM", StringComparison.OrdinalIgnoreCase))
                {
                    idText = value[..^2];
                    period = "AM";
                }
                else if (value.EndsWith("PM", StringComparison.OrdinalIgnoreCase))
                {
                    idText = value[..^2];
                    period = "PM";
                }
                else
                {
                    continue;
                }

                if (!int.TryParse(idText, out int recordId))
                    continue;

                if (!rowIds.Contains(recordId))
                    continue;

                result.Add(new FoundOccurrence
                {
                    RecordId = recordId,
                    Period = period
                });
            }

            return result;
        }

        // Convert calendar rows into chronological AM/PM draws.
        private static List<DrawInfo> BuildDraws(
            List<Calendar> rows)
        {
            var result = new List<DrawInfo>();

            var orderedRows = rows
                .OrderBy(c =>
                    DayOrder.ContainsKey(c.Days ?? "")
                        ? DayOrder[c.Days!]
                        : 999)
                .ThenBy(c => c.Id)
                .ToList();

            foreach (var row in orderedRows)
            {
                result.Add(new DrawInfo
                {
                    RecordId = row.Id,
                    Period = "AM",
                    Break = row.AmBreak
                });

                result.Add(new DrawInfo
                {
                    RecordId = row.Id,
                    Period = "PM",
                    Break = row.PmBreak
                });
            }

            return result;
        }

        // Ignore null, aa and invalid break values.
        private static void AddValidBreaks(
            List<DrawInfo> draws,
            List<string> destination)
        {
            foreach (var draw in draws)
            {
                if (!int.TryParse(draw.Break, out int value))
                    continue;

                if (value < 0 || value > 9)
                    continue;

                destination.Add(value.ToString());
            }
        }

        // A solid break must be present at every valid
        // analysis position.
        private static List<string> CalculateSolidBreaks(
            List<string> positions)
        {
            if (positions.Count == 0)
                return new List<string>();

            var solid = positions
                .Select(value => value)
                .Distinct()
                .ToHashSet();

            foreach (var value in positions)
            {
                solid.IntersectWith(new[] { value });

                if (solid.Count == 0)
                    break;
            }

            return solid
                .OrderBy(value => int.Parse(value))
                .ToList();
        }
    }
}
