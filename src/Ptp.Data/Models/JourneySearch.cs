namespace Ptp.Data.Models {
    public class JourneySearch {
        public required int Page { get; init; }
        public required int PageSize { get; init; }
        public required string SortBy { get; init; }
        public required string Direction { get; init; }
    }
}
