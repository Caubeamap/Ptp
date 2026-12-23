namespace Ptp.Business.Dtos {
    public class JourneyPageDto {
        public List<JourneyListItemDto> Items { get; set; } = new List<JourneyListItemDto>();
        public int TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
    }
}
