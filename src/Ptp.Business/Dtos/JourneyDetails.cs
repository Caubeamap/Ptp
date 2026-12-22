using Ptp.Data.Entities;

namespace Ptp.Business.Dtos {
    public class JourneyDetails {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int CountryId { get; set; }
        public int[] PlaceIds { get; set; } = Array.Empty<int>();
        public DateOnly StartDate { get; set; }
        public DateOnly? EndDate { get; set; }
        public int? DurationDay { get; set; }
        public int? DurationNight { get; set; }
        public int? CurrencyId { get; set; }
        public decimal? Amount { get; set; }
        public JourneyStatus Status { get; set; }
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    }
}
