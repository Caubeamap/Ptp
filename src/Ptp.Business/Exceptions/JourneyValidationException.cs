namespace Ptp.Business.Exceptions {
    public class JourneyValidationException : Exception {
        public Dictionary<string, string> Errors { get; }

        public JourneyValidationException(string message, Dictionary<string, string> errors) : base(message) {
            Errors = errors;
        }
    }
}
