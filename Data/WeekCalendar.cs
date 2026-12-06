
using System;
using System.Collections.Generic;

namespace TwoDPro3.Data
{
    public static class WeekCalendar
    {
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
            [2025] = 53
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
