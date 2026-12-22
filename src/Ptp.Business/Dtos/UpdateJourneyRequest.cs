namespace Ptp.Business.Dtos {
    public class UpdateJourneyRequest : JourneyRequest {
        public byte[]? RowVersion { get; set; }
    }
}
