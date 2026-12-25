namespace Ptp.Business.Dtos {
    public class JourneySearchDto {
        private const int DEFAULT_PAGE_SIZE = 5;

        public string? Search { get; set; }
        public string? Status { get; set; }
        public int? CountryId { get; set; }
        public int? CurrencyId { get; set; }
        public decimal? AmountFrom { get; set; }
        public decimal? AmountTo { get; set; }
        public DateOnly? StartDateFrom { get; set; }
        public DateOnly? StartDateTo { get; set; }
        public DateOnly? EndDateFrom { get; set; }
        public DateOnly? EndDateTo { get; set; }

        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = DEFAULT_PAGE_SIZE;
        public string SortBy { get; set; } = "startDate";
        public string Direction { get; set; } = "asc";
    }
}
