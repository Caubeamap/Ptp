namespace Ptp.Business.Exceptions {
    public class JourneyConcurrentUpdateException : Exception {
        public JourneyConcurrentUpdateException(int id, Exception innerException)
            : base($"Journey {id} was modified by another user.", innerException) {
        }
    }
}
