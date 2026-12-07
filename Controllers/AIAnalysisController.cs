
using Microsoft.AspNetCore.Mvc;
using TwoDPro3.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace TwoDPro3.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AIAnalysisController : ControllerBase
    {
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

            // အပတ်တစ်ပတ်ချင်းစီ၏ Break စာရင်းများ
            var allDayWeekBreaks = new List<HashSet<int>>();
            var dayTimeWeekBreaks = new List<HashSet<int>>();

            var usedFoundIds = new List<string>();
            var foundDays = new List<string>();

            string title1 = $"{request.Number} ထွက်ပြီး တစ်ပတ်အတွင်း";
            string title2 = $"{request.Number} ထွက်ပြီး နောက်တစ်ပတ်";

            foreach (var foundId in request.FoundIds)
            {
                string idText = foundId.Trim();

                string suffix = idText.EndsWith(
                    "AM", StringComparison.OrdinalIgnoreCase)
                    ? "AM"
                    : idText.EndsWith(
                        "PM", StringComparison.OrdinalIgnoreCase)
                        ? "PM"
                        : "";

                if (suffix == "")
                    continue;

                string numberText =
                    idText.Substring(0, idText.Length - 2);

                if (!int.TryParse(numberText, out int calendarId))
                    continue;

                // FoundId နှင့် သက်ဆိုင်သော WeekSet ကို ရှာခြင်း
                foreach (var weekSet in request.WeekSets)
                {
                    var records = weekSet
                        .OrderBy(x => x.Id)
                        .ToList();

                    int foundIndex = records.FindIndex(
                        x => x.Id == calendarId);

                    if (foundIndex < 0)
                        continue;

                    var foundRecord = records[foundIndex];

                    // All Day
                    var allDayBreaks = CollectBreaks(
                        records,
                        foundIndex,
                        suffix,
                        true,
                        out bool hasAllDaySlots);

                    if (hasAllDaySlots)
                    {
                        allDayWeekBreaks.Add(allDayBreaks);
                    }

                    // Day + Time
                    var dayTimeBreaks = CollectBreaks(
                        records,
                        foundIndex,
                        suffix,
                        false,
                        out bool hasDayTimeSlots);

                    if (hasDayTimeSlots)
                    {
                        dayTimeWeekBreaks.Add(dayTimeBreaks);
                    }

                    usedFoundIds.Add(foundId);
                    foundDays.Add(foundRecord.Days ?? "");

                    // FoundId တစ်ခုကို သက်ဆိုင်ရာ WeekSet မှာ
                    // တစ်ကြိမ်သာ အသုံးပြုမည်
                    break;
                }
            }

            // အပတ်အားလုံးမှာ ဘုံပါဝင်သော Break များ
            var allDaySolidBreaks = request.IsAllDay
                ? FindCommonBreaks(allDayWeekBreaks)
                : new List<int>();

            var dayTimeSolidBreaks = !request.IsAllDay
                ? FindCommonBreaks(dayTimeWeekBreaks)
                : new List<int>();

            var results = new List<object>();

            if (usedFoundIds.Count > 0)
            {
                results.Add(new
                {
                    foundId = $"{usedFoundIds.Count} occurrences",
                    weekSetIndex = -1,
                    foundDay = string.Join(", ", foundDays),
                    allDaySolidBreaks = allDaySolidBreaks,
                    dayTimeSolidBreaks = dayTimeSolidBreaks
                });
            }

            return Ok(new
            {
                success = true,
                message = "Solid Break analysis completed.",
                weekSetCount = request.WeekSets.Count,
                foundIdCount = request.FoundIds.Count,
                resultCount = results.Count,
                title1 = title1,
                title2 = title2,
                results = results
            });
        }

        // FoundId မှ သောကြာနေ့ PM အထိ Break များစုခြင်း
        private static HashSet<int> CollectBreaks(
            List<TwoDPro3.Models.Calendar> records,
            int foundIndex,
            string foundTime,
            bool includeFoundSlot,
            out bool hasSlots)
        {
            var breaks = new HashSet<int>();

            hasSlots = false;

            for (int i = foundIndex; i < records.Count; i++)
            {
                var record = records[i];

                string day = record.Days?.Trim() ?? "";

                if (day == "")
                    continue;

                bool isFirstRecord = (i == foundIndex);

                // AM Break
                bool includeAm = true;

                if (isFirstRecord)
                {
                    includeAm =
                        includeFoundSlot && foundTime == "AM";
                }

                if (includeAm)
                {
                    hasSlots = true;
                    AddBreak(record.AmBreak, breaks);
                }

                // PM Break
                bool includePm = true;

                if (isFirstRecord)
                {
                    includePm =
                        foundTime == "AM" || includeFoundSlot;
                }

                if (includePm)
                {
                    hasSlots = true;
                    AddBreak(record.PmBreak, breaks);
                }

                // Friday PM ပြီးလျှင် ရပ်မည်
                if (day.Equals(
                    "Friday",
                    StringComparison.OrdinalIgnoreCase))
                {
                    break;
                }
            }

            return breaks;
        }

        // Break တစ်ခုကို Set ထဲထည့်ခြင်း
        private static void AddBreak(
            string? breakValue,
            HashSet<int> breaks)
        {
            if (int.TryParse(breakValue?.Trim(), out int value))
            {
                breaks.Add(value);
            }
        }

        // အပတ်တစ်ပတ်စီတွင် အနည်းဆုံးတစ်ကြိမ်စီ ပါဝင်သော Break များ
        private static List<int> FindCommonBreaks(
            List<HashSet<int>> weekBreaks)
        {
            if (weekBreaks.Count == 0)
                return new List<int>();

            var commonBreaks = new HashSet<int>(
                weekBreaks[0]);

            foreach (var week in weekBreaks.Skip(1))
            {
                commonBreaks.IntersectWith(week);
            }

            return commonBreaks
                .OrderBy(x => x)
                .ToList();
        }
    }
}
