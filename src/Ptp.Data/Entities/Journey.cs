using Ptp.Data.Enums;

namespace Ptp.Data.Entities {
    public class Journey {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int CountryId { get; set; }
        public JourneyStatus Status { get; set; } = JourneyStatus.Planning;
        public DateOnly StartDate { get; set; }
        public DateOnly? EndDate { get; set; }
        public int? DurationDay { get; set; }
        public int? DurationNight { get; set; }
        public int? CurrencyId { get; set; }
        public decimal? Amount { get; set; }
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();
        public Country? Country { get; set; }
        public Currency? Currency { get; set; }
        public ICollection<JourneyPlace> JourneyPlaces { get; set; } = new List<JourneyPlace>();
    }
}
