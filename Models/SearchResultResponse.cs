
using System.Collections.Generic;

namespace TwoDPro3.Models
{
    public class SearchResultResponse
    {
        public List<List<Calendar>> ResultGroups { get; set; } = new();

        public List<string> FoundRecordIds { get; set; } = new();
    }
}
