namespace Ptp.Business.Dtos {
    public class DeleteJourneyItemDto {
        public required int Id { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
