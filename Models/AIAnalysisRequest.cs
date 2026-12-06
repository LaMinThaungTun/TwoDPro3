
using System.Collections.Generic;

namespace TwoDPro3.Models
{
    public class AIAnalysisRequest
    {
        
        public List<List<Calendar>> ResultGroups { get; set; } = new();

        public int FoundRecordId { get; set; }


        // Search 
        public string SelectedValue { get; set; } = string.Empty;

        public string Number { get; set; } = string.Empty;

        public string Number2 { get; set; } = string.Empty;

        public string ApiDay { get; set; } = string.Empty;

        public string ApiTime { get; set; } = string.Empty;

        // SearchTyes
        public string SearchType { get; set; } = string.Empty;

        public string SearchType2 { get; set; } = string.Empty;
    }
}
