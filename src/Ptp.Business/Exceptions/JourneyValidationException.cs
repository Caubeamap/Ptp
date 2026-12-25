namespace Ptp.Business.Exceptions {
    public class JourneyValidationException : Exception {
        public JourneyValidationException(string message, Dictionary<string, string> errors) : base(message) {
            Errors = errors;
        }

        public Dictionary<string, string> Errors { get; }
    }
}
