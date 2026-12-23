namespace Ptp.Data.Models {
    public class JourneyPage {
        public List<JourneyListItem> Items { get; set; } = new List<JourneyListItem>();
        public int TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
    }
}
