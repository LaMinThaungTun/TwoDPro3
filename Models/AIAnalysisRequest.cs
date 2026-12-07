
using System.Collections.Generic;

namespace TwoDPro3.Models
{
    public class AIAnalysisRequest
    {
        public List<List<Calendar>> WeekSets { get; set; } = new();
        public List<string> FoundIds { get; set; } = new();

        public bool IsAllDay { get; set; }

        public string Number { get; set; } = string.Empty;

        public string Title { get; set; } = string.Empty;
    }
}
