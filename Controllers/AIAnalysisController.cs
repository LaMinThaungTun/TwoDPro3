
using Microsoft.AspNetCore.Mvc;
using TwoDPro3.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using TwoDPro3.Services;

namespace TwoDPro3.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AIAnalysisController : ControllerBase
    {

        private readonly AIAnalysisService _aiAnalysisService;

        public AIAnalysisController(AIAnalysisService aiAnalysisService)
        {
            _aiAnalysisService = aiAnalysisService;
        }

        private static readonly Dictionary<string, int> DayOrder = new()
        {
            ["Monday"] = 1,
            ["Tuesday"] = 2,
            ["Wednesday"] = 3,
            ["Thursday"] = 4,
            ["Friday"] = 5
        };

        private static readonly Dictionary<string, string> BurmeseDays = new()
        {
            ["Monday"] = "တနင်္လာ",
            ["Tuesday"] = "အင်္ဂါ",
            ["Wednesday"] = "ဗုဒ္ဓဟူး",
            ["Thursday"] = "ကြာသပတေး",
            ["Friday"] = "သောကြာ"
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

            public string? DigitOne { get; set; }
            public string? DigitTwo { get; set; }

        }

        private sealed class CombinationDrawInfo
        {
            public int RecordId { get; set; }
            public string Period { get; set; } = "";

            public string? CNum { get; set; }
        }

        private sealed class OccurrenceResult
        {
            public string FoundId { get; set; } = "";
            public int WeekSetIndex { get; set; }
            public string FoundDay { get; set; } = "";
        }


        /////////////////////////////////////////////////////////////////////////////////////////////////
        ///////////////////////////////////////////////////////////////////////////////////////////////// Analyze start
        [HttpPost("analyze")]
        public async Task<IActionResult> Analyze([FromBody] AIAnalysisRequest request)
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
                request.FoundIds.Count == 0 ||
                string.IsNullOrWhiteSpace(request.Number))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "No analysis data found."
                });
            }


            ///////////////////////////////////////////////////////////////////////// Windows
            /////////////////////////////////////////////////////////////////////////

            // Solid Break
            var currentWeekWindows = new List<HashSet<int>>();
            var nextWeekWindows = new List<HashSet<int>>();


            // Solid Digit
            var currentWeekDigitWindows = new List<HashSet<int>>();
            var nextWeekDigitWindows = new List<HashSet<int>>();

            // Solid Digit One
            var currentWeekDigitOneWindows = new List<HashSet<int>>();
            var nextWeekDigitOneWindows = new List<HashSet<int>>();

            // Solid Digit Two
            var currentWeekDigitTwoWindows = new List<HashSet<int>>();
            var nextWeekDigitTwoWindows = new List<HashSet<int>>();

            // Solid Combination
            var currentWeekCombinationWindows = new List<List<string>>();

            var nextWeekCombinationWindows = new List<List<string>>();

            var nextCombinationWindowDebug = new List<object>();


            /////////////////////////////////////////////////////////////////////////
            /////////////////////////////////////////////////////////////////////////


            var occurrenceResults = new List<OccurrenceResult>();

            int currentWeekPositionCount = 0;
            int nextWeekPositionCount = 0;

            for (int weekSetIndex = 0;
                 weekSetIndex < request.WeekSets.Count;
                 weekSetIndex++)
            {
                var weekSet = request.WeekSets[weekSetIndex];

                // နောက်ဆုံး Fourweekset ကို Combination windows နှစ်ခုစလုံးတွင် မထည့်ပါ။
                bool isLatestWeekSet =
                    weekSetIndex == request.WeekSets.Count - 1;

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

                // First found occurrence in this week.
                var firstFound = foundIdsInWeek
                    .OrderBy(f => f.RecordId)
                    .ThenBy(f => f.Period == "AM" ? 0 : 1)
                    .First();

                // For a paired search, when both AM and PM
                // are found on the same record, start after PM.
                if (!request.IsAllDay)
                {
                    bool hasAm = foundIdsInWeek.Any(f =>
                        f.RecordId == firstFound.RecordId &&
                        f.Period == "AM");

                    bool hasPm = foundIdsInWeek.Any(f =>
                        f.RecordId == firstFound.RecordId &&
                        f.Period == "PM");

                    if (hasAm && hasPm)
                    {
                        firstFound = new FoundOccurrence
                        {
                            RecordId = firstFound.RecordId,
                            Period = "PM"
                        };
                    }
                }

                var currentDraws = BuildDraws(foundWeek.Rows);

                int foundIndex = currentDraws.FindIndex(d =>
                    d.RecordId == firstFound.RecordId &&
                    d.Period == firstFound.Period);

                if (foundIndex < 0)
                    continue;

                var foundRow = foundWeek.Rows.FirstOrDefault(
                    r => r.Id == firstFound.RecordId);

                if (foundRow == null)
                    continue;

                occurrenceResults.Add(new OccurrenceResult
                {
                    FoundId = $"{firstFound.RecordId}{firstFound.Period}",
                    WeekSetIndex = occurrenceResults.Count,
                    FoundDay = foundRow.Days ?? ""
                });



                var remainingDraws = currentDraws
                    .Skip(foundIndex + 1)
                    .ToList();

                /////////////////////////////////////////////////////////////////////////
                ///////////////////////////////////////////////////////////////////////// Solid Combination Windows


                var currentCombinationDraws = BuildCombinationDraws(foundWeek.Rows)
                    .Skip(foundIndex + 1)
                    .ToList();


                bool currentIsHoliday = currentCombinationDraws.Count > 0 &&
                    currentCombinationDraws.All(d =>
                        string.Equals(
                            d.CNum?.Trim(),
                            "aa",
                            StringComparison.OrdinalIgnoreCase));

                if (!isLatestWeekSet && !currentIsHoliday)
                {
                    var currentCombinationNumbers = currentCombinationDraws
                        .Select(d => d.CNum?.Trim())
                        .Where(n => n is { Length: 2 }
                                && n.All(char.IsDigit)
                                && n[0] != n[1])
                        .Select(n => n!)
                        .ToList();

                    currentWeekCombinationWindows.Add(
                        currentCombinationNumbers);
                }



                // Next Week: Monday AM မှ Friday PM အထိ AM + PM
                var nextCombinationDraws = BuildCombinationDraws(nextWeek.Rows);

                bool nextIsHoliday = nextCombinationDraws.Count > 0 &&
                    nextCombinationDraws.All(d =>
                        string.Equals(
                            d.CNum?.Trim(),
                            "aa",
                            StringComparison.OrdinalIgnoreCase));

                var nextCombinationNumbers = nextCombinationDraws
                    .Select(d => d.CNum?.Trim())
                    .Where(n => n is { Length: 2 }
                            && n.All(char.IsDigit)
                            && n[0] != n[1])
                    .Select(n => n!)
                    .ToList();

                // Debug: 
                nextCombinationWindowDebug.Add(new
                {
                    weekSetIndex = weekSetIndex,
                    year = nextWeek.Year,
                    week = nextWeek.Week,
                    isHoliday = nextIsHoliday,
                    includedInCombinationCalculation = !isLatestWeekSet,

                    allDraws = nextCombinationDraws.Select(d => new
                    {
                        d.RecordId,
                        d.Period,
                        value = d.CNum
                    }).ToList(),

                    eligibleNumbers = nextCombinationNumbers
                });

                if (!isLatestWeekSet && !nextIsHoliday)
                {
                    nextWeekCombinationWindows.Add(nextCombinationNumbers);
                }



                ///////////////////////////////////////////////////////////////////////// 
                ///////////////////////////////////////////////////////////////////////// Current week Get Valid

                var currentBreaks = GetValidBreaks(remainingDraws);

                // Current Week Breaks
                if (currentBreaks.Count > 0)
                {
                    currentWeekWindows.Add(
                        currentBreaks.ToHashSet());

                    currentWeekPositionCount += currentBreaks.Count;
                }

                // Current Week Digits
                var currentDigits = GetValidDigits(remainingDraws);

                if (currentDigits.Count > 0)
                {
                    currentWeekDigitWindows.Add(
                        currentDigits.ToHashSet());
                }

                // Current Week Digit One
                var currentDigitOnes = GetValidDigitOnes(remainingDraws);

                if (currentDigitOnes.Count > 0)
                {
                    currentWeekDigitOneWindows.Add(
                        currentDigitOnes.ToHashSet());
                }

                // Current Week Digit Two
                var currentDigitTwos = GetValidDigitTwos(remainingDraws);

                if (currentDigitTwos.Count > 0)
                {
                    currentWeekDigitTwoWindows.Add(
                        currentDigitTwos.ToHashSet());
                }

                //////////////////////////////////////////////////////////////////////////Next Week Get Valid
                // Monday AM through Friday PM.
                var nextWeekDraws = BuildDraws(nextWeek.Rows);

                var nextBreaks = GetValidBreaks(nextWeekDraws);

                // Next Week Breaks
                if (nextBreaks.Count > 0)
                {
                    nextWeekWindows.Add(
                        nextBreaks.ToHashSet());

                    nextWeekPositionCount += nextBreaks.Count;
                }

                // Next Week Digits
                var nextDigits = GetValidDigits(nextWeekDraws);

                if (nextDigits.Count > 0)
                {
                    nextWeekDigitWindows.Add(
                        nextDigits.ToHashSet());
                }

                // Next Week Digit One
                var nextDigitOnes = GetValidDigitOnes(nextWeekDraws);

                if (nextDigitOnes.Count > 0)
                {
                    nextWeekDigitOneWindows.Add(
                        nextDigitOnes.ToHashSet());
                }

                // Next Week Digit Two
                var nextDigitTwos = GetValidDigitTwos(nextWeekDraws);

                if (nextDigitTwos.Count > 0)
                {
                    nextWeekDigitTwoWindows.Add(
                        nextDigitTwos.ToHashSet());
                }

                ///////////////////////////////////////////////////////////////////////// 
                /////////////////////////////////////////////////////////////////////////
            }



            ///////////////////////////////////////////////////////////////////////// Current and Next Solids
            /////////////////////////////////////////////////////////////////////////
            var currentSolidBreaks =
                CalculateSolidValues(currentWeekWindows);

            var nextSolidBreaks =
                CalculateSolidValues(nextWeekWindows);

            var currentSolidDigits =
                CalculateSolidValues(currentWeekDigitWindows);

            var nextSolidDigits =
                CalculateSolidValues(nextWeekDigitWindows);

            var currentSolidDigitOnes =
                CalculateSolidValues(currentWeekDigitOneWindows);

            var nextSolidDigitOnes =
                CalculateSolidValues(nextWeekDigitOneWindows);

            var currentSolidDigitTwos =
                CalculateSolidValues(currentWeekDigitTwoWindows);

            var nextSolidDigitTwos =
                CalculateSolidValues(nextWeekDigitTwoWindows);

            var currentSolidCombinations =
                CalculateSolidCombinations(currentWeekCombinationWindows);

            var combinationDebug = new
            {
                windowCount = nextWeekCombinationWindows.Count,
                windows = nextWeekCombinationWindows,
                result = CalculateSolidCombinations(nextWeekCombinationWindows)
            };


            var nextSolidCombinations = combinationDebug.result;

            //var nextSolidCombinations =
            //  CalculateSolidCombinations(nextWeekCombinationWindows);


            /////////////////////////////////////////////////////////////////////////
            /////////////////////////////////////////////////////////////////////////

            // Titles are generated using the Number already sent
            // from MAUI. No additional database query is needed.
            string foundDay = occurrenceResults.Count > 0
                ? occurrenceResults[0].FoundDay
                : "";

            string foundPeriod = occurrenceResults.Count > 0
                ? occurrenceResults[0].FoundId[^2..]
                : "";

            string burmeseDay =
                BurmeseDays.TryGetValue(foundDay, out var dayName)
                    ? dayName
                    : foundDay;

            string periodName = foundPeriod == "AM"
                    ? "နေ့လယ်"
                : foundPeriod == "PM"
                    ? "ညနေ"
                    : "";

            string foundDescription =
                string.IsNullOrWhiteSpace(foundDay)
                    ? request.Number
                    : $"{request.Number} {burmeseDay} {periodName}";

            string title1 =
                $"{foundDescription} ထွက်ပြီး တစ်ပတ်အတွင်း";

            string title2 =
                $"{foundDescription} ထွက်ပြီး နောက်တစ်ပတ်";

            ////////////////////////////////////////////////////////////////////////// Not Founds
            //////////////////////////////////////////////////////////////////////////
            var results = occurrenceResults.Select(o => new
            {
                foundId = o.FoundId,
                weekSetIndex = o.WeekSetIndex,
                foundDay = o.FoundDay,

                withinOneWeekSolidBreaks =
                currentSolidBreaks.Count > 0
                    ? currentSolidBreaks.Select(x => x.ToString()).ToList()
                    : new List<string> { "မရှိ" },

                nextWeekSolidBreaks =
                nextSolidBreaks.Count > 0
                    ? nextSolidBreaks.Select(x => x.ToString()).ToList()
                    : new List<string> { "မရှိ" },


                withinOneWeekSolidDigits =
                currentSolidDigits.Count > 0
                    ? currentSolidDigits.Select(x => x.ToString()).ToList()
                    : new List<string> { "မရှိ" },

                nextWeekSolidDigits =
                nextSolidDigits.Count > 0
                    ? nextSolidDigits.Select(x => x.ToString()).ToList()
                    : new List<string> { "မရှိ" },


                withinOneWeekSolidDigitOnes =
                currentSolidDigitOnes.Count > 0
                    ? currentSolidDigitOnes.Select(x => x.ToString()).ToList()
                    : new List<string> { "မရှိ" },

                nextWeekSolidDigitOnes =
                nextSolidDigitOnes.Count > 0
                    ? nextSolidDigitOnes.Select(x => x.ToString()).ToList()
                    : new List<string> { "မရှိ" },


                withinOneWeekSolidDigitTwos =
                currentSolidDigitTwos.Count > 0
                    ? currentSolidDigitTwos.Select(x => x.ToString()).ToList()
                    : new List<string> { "မရှိ" },

                nextWeekSolidDigitTwos =
                nextSolidDigitTwos.Count > 0
                    ? nextSolidDigitTwos.Select(x => x.ToString()).ToList()
                    : new List<string> { "မရှိ" },

                withinOneWeekSolidCombinations =
                currentSolidCombinations.Count > 0
                    ? currentSolidCombinations
                    : new List<string> { "မရှိ" },

                nextWeekSolidCombinations =
                nextSolidCombinations.Count > 0
                    ? nextSolidCombinations
                    : new List<string> { "မရှိ" }

            }).ToList();



            //////////////////////////////////////////////////////////////////////////
            //////////////////////////////////////////////////////////////////////////



            var solidAnalysis = new
            {
                currentWeek = new
                {
                    checkedPositionCount = currentWeekPositionCount,
                    checkedWindowCount = currentWeekWindows.Count,
                    solidBreaks = currentSolidBreaks,
                    solidDigits = currentSolidDigits,
                    solidDigitOnes = currentSolidDigitOnes,
                    solidDigitTwos = currentSolidDigitTwos,
                    solidCombinations = currentSolidCombinations
                },

                nextWeek = new
                {
                    checkedPositionCount = nextWeekPositionCount,
                    checkedWindowCount = nextWeekWindows.Count,
                    solidBreaks = nextSolidBreaks,
                    solidDigits = nextSolidDigits,
                    solidDigitOnes = nextSolidDigitOnes,
                    solidDigitTwos = nextSolidDigitTwos,
                    solidCombinations = nextSolidCombinations
                }
            };

            var geminiPrompt = _aiAnalysisService.BuildPrompt(
                request,
                solidAnalysis
            );


            string? geminiResult = null;
            string? geminiError = null;

            try
            {
                geminiResult = await _aiAnalysisService.AnalyzeWithGeminiAsync(
                    geminiPrompt
                );
            }
            catch (Exception ex)
            {
                geminiError = ex.Message;
            }


            //////////////////////////////////////////////////////////////////////////
            //////////////////////////////////////////////////////////////////////////

            return Ok(new
            {
                success = true,

                message = "Analysis completed.",

                weekSetCount = request.WeekSets.Count,

                foundIdCount = request.FoundIds.Count,

                resultCount = results.Count,

                title1 = title1,

                title2 = title2,

                results = results,

                geminiResult = geminiResult,

                geminiError = geminiError,

                analyzedOccurrenceCount = occurrenceResults.Count,

                nextCombinationWindowDebug = nextCombinationWindowDebug,
                ////////////////////////////////////////////////////////////////////////// Founds
                //////////////////////////////////////////////////////////////////////////
                currentWeek = new
                {
                    checkedPositionCount = currentWeekPositionCount,
                    checkedWindowCount = currentWeekWindows.Count,
                    solidBreaks = currentSolidBreaks,
                    solidDigits = currentSolidDigits,
                    solidDigitOnes = currentSolidDigitOnes,
                    solidDigitTwos = currentSolidDigitTwos,
                    solidCombinations = currentSolidCombinations
                },

                nextWeek = new
                {
                    checkedPositionCount = nextWeekPositionCount,
                    checkedWindowCount = nextWeekWindows.Count,
                    solidBreaks = nextSolidBreaks,
                    solidDigits = nextSolidDigits,
                    solidDigitOnes = nextSolidDigitOnes,
                    solidDigitTwos = nextSolidDigitTwos,
                    solidCombinations = nextSolidCombinations,
                    nextCombinationCalculationDebug = combinationDebug

                }


            });
        }

        //////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////// Analye End



        ///////////////////////////////////////////////////////////////////////////// GetFoundOccurrences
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
                if (string.IsNullOrWhiteSpace(value) ||
                    value.Length < 3)
                    continue;

                string period = value[^2..].ToUpperInvariant();
                string idText = value[..^2];

                if (period != "AM" && period != "PM")
                    continue;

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

        ////////////////////////////////////////////////////////////////////////////////// Build Draws()
        //////////////////////////////////////////////////////////////////////////////////
        private static List<DrawInfo> BuildDraws(List<Calendar> rows)
        {
            var result = new List<DrawInfo>();

            var orderedRows = rows
                .OrderBy(c =>
                    DayOrder.TryGetValue(c.Days ?? "", out int order)
                        ? order
                        : 999)
                .ThenBy(c => c.Id)
                .ToList();

            foreach (var row in orderedRows)
            {
                // AM Draw
                result.Add(new DrawInfo
                {
                    RecordId = row.Id,
                    Period = "AM",
                    Break = row.AmBreak,
                    DigitOne = row.AmDgOne,
                    DigitTwo = row.AmDgTwo
                });

                // PM Draw
                result.Add(new DrawInfo
                {
                    RecordId = row.Id,
                    Period = "PM",
                    Break = row.PmBreak,
                    DigitOne = row.PmDgOne,
                    DigitTwo = row.PmDgTwo
                });
            }

            return result;
        }

        ////////////////////////////////////////////////////////////////////////////////// BuildCombinationDraws()
        //////////////////////////////////////////////////////////////////////////////////
        private static List<CombinationDrawInfo> BuildCombinationDraws(List<Calendar> rows)
        {
            var result = new List<CombinationDrawInfo>();

            var orderedRows = rows
                .OrderBy(c =>
                    DayOrder.TryGetValue(c.Days ?? "", out int order)
                        ? order
                        : 999)
                .ThenBy(c => c.Id)
                .ToList();

            foreach (var row in orderedRows)
            {
                // AM
                result.Add(new CombinationDrawInfo
                {
                    RecordId = row.Id,
                    Period = "AM",
                    CNum = row.Am
                });

                // PM
                result.Add(new CombinationDrawInfo
                {
                    RecordId = row.Id,
                    Period = "PM",
                    CNum = row.Pm
                });
            }

            return result;
        }


        ////////////////////////////////////////////////////////////////////////////////////// GetValid Methods 
        //////////////////////////////////////////////////////////////////////////////////////
        private static List<int> GetValidBreaks(
            List<DrawInfo> draws)
        {
            var result = new List<int>();

            foreach (var draw in draws)
            {
                if (!int.TryParse(draw.Break, out int value))
                    continue;

                if (value < 0 || value > 9)
                    continue;

                result.Add(value);
            }

            return result;
        }

        private static List<int> GetValidDigits(List<DrawInfo> draws)
        {
            var result = new List<int>();

            foreach (var draw in draws)
            {
                if (int.TryParse(draw.DigitOne, out int digitOne) &&
                    digitOne >= 0 && digitOne <= 9)
                {
                    result.Add(digitOne);
                }

                if (int.TryParse(draw.DigitTwo, out int digitTwo) &&
                    digitTwo >= 0 && digitTwo <= 9)
                {
                    result.Add(digitTwo);
                }
            }

            return result;
        }


        private static List<int> GetValidDigitOnes(List<DrawInfo> draws)
        {
            var result = new List<int>();

            foreach (var draw in draws)
            {
                if (int.TryParse(draw.DigitOne, out int value) &&
                    value >= 0 && value <= 9)
                {
                    result.Add(value);
                }
            }

            return result;
        }

        private static List<int> GetValidDigitTwos(List<DrawInfo> draws)
        {
            var result = new List<int>();

            foreach (var draw in draws)
            {
                if (int.TryParse(draw.DigitTwo, out int value) &&
                    value >= 0 && value <= 9)
                {
                    result.Add(value);
                }
            }

            return result;
        }


        ////////////////////////////////////////////////////////////////////////////////////// CalculateSolidValues
        //////////////////////////////////////////////////////////////////////////////////////


        private static List<int> CalculateSolidValues(List<HashSet<int>> windows)
        {
            if (windows.Count == 0)
                return new List<int>();

            var solid = new HashSet<int>(windows[0]);

            foreach (var window in windows.Skip(1))
            {
                solid.IntersectWith(window);

                if (solid.Count == 0)
                    break;
            }

            return solid
                .OrderBy(value => value)
                .ToList();
        }



        private static List<string> GenerateDigitCombinations(int size)
        {
            var result = new List<string>();
            const string digits = "0123456789";

            void Build(string current, int start)
            {
                if (current.Length == size)
                {
                    result.Add(current);
                    return;
                }

                for (int i = start; i < digits.Length; i++)
                {
                    Build(current + digits[i], i + 1);
                }
            }

            Build("", 0);

            return result;
        }

        ///////////////////////////////////////////////////////////////////////////// CalculateSolidCombinations
        private static List<string> CalculateSolidCombinations(List<List<string>> windows)
        {
            if (windows.Count == 0)
                return new List<string>();


            if (windows.Any(window => window.Count == 0))
                return new List<string>();


            var candidates = new List<string>();

            for (int size = 3; size <= 4; size++)
            {
                candidates.AddRange(
                    GenerateDigitCombinations(size));
            }


            var solidCombinations = candidates
                .Where(combo =>
                    windows.All(window =>
                        window.Any(number =>
                            number.Length == 2 &&
                            combo.Contains(number[0]) &&
                            combo.Contains(number[1])
                        )
                    )
                )
                .ToList();



            var finalCombinations = solidCombinations
                .Where(combo =>
                    !solidCombinations.Any(other =>
                        other.Length > combo.Length &&
                        combo.All(digit => other.Contains(digit))
                    )
                )
                .OrderByDescending(combo => combo.Length)
                .ThenBy(combo => combo)
                .ToList();

            return finalCombinations;
        }





    }
}
