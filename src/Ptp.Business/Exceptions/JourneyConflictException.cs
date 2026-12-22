namespace Ptp.Business.Exceptions {
    public class JourneyConflictException : Exception {
        public JourneyConflictException(int id, Exception innerException)
            : base($"Journey {id} was modified by another user.", innerException) {
        }
    }
}
