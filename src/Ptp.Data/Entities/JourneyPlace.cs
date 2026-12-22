namespace Ptp.Data.Entities {
    public class JourneyPlace {
        public int JourneyId { get; set; }
        public int PlaceId { get; set; }
        public Journey? Journey { get; set; }
        public Place? Place { get; set; }
    }
}
