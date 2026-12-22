namespace Ptp.Data.Entities {
    public class Place {
        public int Id { get; set; }
        public int CountryId { get; set; }
        public string Name { get; set; } = string.Empty;
        public Country? Country { get; set; }
        public ICollection<JourneyPlace> JourneyPlaces { get; set; } = new List<JourneyPlace>();
    }
}
