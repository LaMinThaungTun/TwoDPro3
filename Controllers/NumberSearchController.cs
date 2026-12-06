
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TwoDPro3.Data;
using TwoDPro3.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace TwoDPro3.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class NumberSearchController : ControllerBase
    {
        private readonly CalendarContext _context;

        public NumberSearchController(CalendarContext context)
        {
            _context = context;
        }

        // Order for weekdays
        private static readonly Dictionary<string, int> DayOrder = new()
        {
            ["Monday"] = 1,
            ["Tuesday"] = 2,
            ["Wednesday"] = 3,
            ["Thursday"] = 4,
            ["Friday"] = 5
        };

        // Burmese weekday names for title
        private static readonly Dictionary<string, string> DayNames = new()
        {
            ["Monday"] = "တနင်္လာ",
            ["Tuesday"] = "အင်္ဂါ",
            ["Wednesday"] = "ဗုဒ္ဓဟူး",
            ["Thursday"] = "ကြာသပတေး",
            ["Friday"] = "သောကြာ"
        };

        // Endpoint 1: Search across ALL days (AM + PM)
        [HttpGet("alldays")]
        public async Task<IActionResult> SearchAllDays(string number)
        {
            var foundRows = await _context.Table1
                .Where(c => c.Am == number || c.Pm == number)
                .OrderBy(c => c.Id)
                .ToListAsync();

            if (!foundRows.Any())
                return NotFound("No results found.");

            var result = await GetFourWeekSetsAsync(foundRows, number);

            string title = $"{number} နေ့စဉ် ထွက်စဉ်တူ";

            return Ok(new
            {
                weekSets = result.WeekSets,
                foundIds = result.FoundIds,
                title
            });
        }

        // Endpoint 2: Search with Day + Time filter
        [HttpGet("weeksets")]
        public async Task<IActionResult> SearchWeekSets(
            string number, string day, bool am = false, bool pm = false)
        {
            if (!DayOrder.ContainsKey(day))
                return BadRequest("Invalid day. Use Monday–Friday.");

            IQueryable<Calendar> query =
                _context.Table1.Where(c => c.Days == day);

            if (am && pm)
            {
                query = query.Where(c => c.Am == number || c.Pm == number);
            }
            else if (am)
            {
                query = query.Where(c => c.Am == number);
            }
            else if (pm)
            {
                query = query.Where(c => c.Pm == number);
            }
            else
            {
                return BadRequest("At least one of AM or PM must be true.");
            }

            var foundRows = await query
                .OrderBy(c => c.Id)
                .ToListAsync();

            if (!foundRows.Any())
                return NotFound("No results found.");

            var result = await GetFourWeekSetsAsync(foundRows, number);

            string dayName = DayNames[day];

            string timeName = am && pm
                ? "နေကုန်"
                : am ? "နေ့လယ်" : "ညနေ";

            string title = $"{number} {dayName} {timeName} ထွက်စဉ်တူ";

            return Ok(new
            {
                weekSets = result.WeekSets,
                foundIds = result.FoundIds,
                title
            });
        }

        // Helper: Fetch 4-week blocks around each found row
        // Also extract Found IDs from the original foundRows
        private async Task<(
            List<List<Calendar>> WeekSets,
            List<string> FoundIds
        )> GetFourWeekSetsAsync(
            List<Calendar> foundRows,
            string number)
        {
            // Extract matching record IDs and AM/PM
            var foundIds = new List<string>();

            foreach (var row in foundRows)
            {
                if (row.Am == number)
                    foundIds.Add($"{row.Id}AM");

                if (row.Pm == number)
                    foundIds.Add($"{row.Id}PM");
            }

            // Original WeekSet logic starts here
            var weekSets = new List<List<Calendar>>();
            var processedWeeks = new HashSet<(int year, int week)>();

            foreach (var row in foundRows)
            {
                var baseKey = (row.Years, row.Weeks);

                if (processedWeeks.Contains(baseKey))
                    continue;

                processedWeeks.Add(baseKey);

                var offsets = new int[] { -2, -1, 0, 1 };

                var normalizedWeeks = offsets
                    .Select(offset => WeekCalendar.NormalizeWeek(row.Years, row.Weeks + offset))
                    .Distinct()
                    .ToList();

                var block = new List<Calendar>();

                foreach (var (normYear, normWeek) in normalizedWeeks)
                {
                    var weekRows = await _context.Table1
                        .Where(c => c.Years == normYear && c.Weeks == normWeek)
                        .ToListAsync();

                    if (weekRows.Any())
                    {
                        var ordered = weekRows
                            .OrderBy(c => DayOrder.ContainsKey(c.Days) ? DayOrder[c.Days] : 999)
                            .ThenBy(c => c.Id)
                            .ToList();

                        block.AddRange(ordered);
                    }
                }

                if (block.Any())
                {
                    var uniqueBlock = block
                        .GroupBy(c => c.Id)
                        .Select(g => g.First())
                        .OrderBy(c => c.Id)
                        .ToList();

                    weekSets.Add(uniqueBlock);
                }
            }

            weekSets = weekSets
                .OrderBy(b => b.Min(c => c.Id))
                .ToList();

            return (weekSets, foundIds);
        }
    }
}
