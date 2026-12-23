namespace Ptp.Business.Dtos {
    public class JourneySearchDto {
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 5;
        public string SortBy { get; set; } = "startDate";
        public string Direction { get; set; } = "asc";
    }
}
