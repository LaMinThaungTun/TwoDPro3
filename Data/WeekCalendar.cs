
using System.Collections.Generic;

namespace TwoDPro3.Data
{
    public static class WeekCalendar
    {
        // Weeks in each year
        private static readonly Dictionary<int, int> WeeksInYear = new()
        {
            [2013] = 52,
            [2014] = 53,
            [2015] = 52,
            [2016] = 52,
            [2017] = 52,
            [2018] = 53,
            [2019] = 52,
            [2020] = 52,
            [2021] = 52,
            [2022] = 52,
            [2023] = 52,
            [2024] = 52,
            [2025] = 53,
            [2026] = 52,
            [2027] = 52
        };

        // Order for weekdays
        public static readonly Dictionary<string, int> DayOrder = new()
        {
            ["Monday"] = 1,
            ["Tuesday"] = 2,
            ["Wednesday"] = 3,
            ["Thursday"] = 4,
            ["Friday"] = 5
        };

        // Burmese weekday names for title
        public static readonly Dictionary<string, string> DayNames = new()
        {
            ["Monday"] = "တနင်္လာ",
            ["Tuesday"] = "အင်္ဂါ",
            ["Wednesday"] = "ဗုဒ္ဓဟူး",
            ["Thursday"] = "ကြာသပတေး",
            ["Friday"] = "သောကြာ"
        };

        public static int GetWeeksInYear(int year)
        {
            if (WeeksInYear.TryGetValue(year, out int weeks))
                return weeks;

            return 52;
        }

        public static (int Year, int Week) NormalizeWeek(
            int year, int week)
        {
            while (week < 1)
            {
                year--;
                week += GetWeeksInYear(year);
            }

            while (week > GetWeeksInYear(year))
            {
                week -= GetWeeksInYear(year);
                year++;
            }

            return (year, week);
        }
    }
}
