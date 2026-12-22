namespace Ptp.Data.Entities {
    public class Country {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public ICollection<Place> Places { get; set; } = new List<Place>();
        public ICollection<Journey> Journeys { get; set; } = new List<Journey>();
    }
}
