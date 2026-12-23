namespace Ptp.Business.Dtos {
    public class UpdateJourneyRequestDto : JourneyRequestDto {
        public byte[]? RowVersion { get; set; }
    }
}
