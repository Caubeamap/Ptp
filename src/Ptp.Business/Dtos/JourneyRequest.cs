using Ptp.Data.Entities;

namespace Ptp.Business.Dtos {
    public class JourneyRequest {
        public string? Name { get; set; }
        public string? Description { get; set; }
        public int? CountryId { get; set; }
        public int[]? PlaceIds { get; set; }
        public DateOnly? StartDate { get; set; }
        public DateOnly? EndDate { get; set; }
        public int? DurationDay { get; set; }
        public int? DurationNight { get; set; }
        public int? CurrencyId { get; set; }
        public decimal? Amount { get; set; }
        public JourneyStatus? Status { get; set; }
    }
}
