namespace Ptp.Business.Exceptions {
    public class JourneyDeletionNotAllowedException : Exception {
        public JourneyDeletionNotAllowedException(int id)
            : base($"Journey {id} cannot be deleted because its status is not Planning.") {
        }
    }
}
