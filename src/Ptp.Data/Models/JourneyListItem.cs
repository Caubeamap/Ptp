using Ptp.Data.Entities;

namespace Ptp.Data.Models {
    public class JourneyListItem {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string CountryName { get; set; } = string.Empty;
        public string CountryCode { get; set; } = string.Empty;
        public DateOnly StartDate { get; set; }
        public DateOnly? EndDate { get; set; }
        public string? CurrencyCode { get; set; }
        public decimal? Amount { get; set; }
        public JourneyStatus Status { get; set; }
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    }
}
