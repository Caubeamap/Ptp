namespace Ptp.Business.Exceptions {
    public class JourneyNotFoundException : Exception {
        public JourneyNotFoundException(int id, Exception? innerException = null)
            : base($"Journey {id} was not found.", innerException) {
        }
    }
}
