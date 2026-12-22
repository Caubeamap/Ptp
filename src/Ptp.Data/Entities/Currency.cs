namespace Ptp.Data.Entities {
    public class Currency {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public ICollection<Journey> Journeys { get; set; } = new List<Journey>();
    }
}
