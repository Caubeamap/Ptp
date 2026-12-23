using System.Resources;
using Microsoft.AspNetCore.Diagnostics;
using Ptp.Business.Exceptions;

namespace Ptp.Api.ExceptionHandlers {
    public class GlobalExceptionHandler : IExceptionHandler {
        private static readonly ResourceManager s_messages = new ResourceManager(typeof(GlobalExceptionHandler));
        private readonly ILogger<GlobalExceptionHandler> m_logger;

        public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) {
            m_logger = logger;
        }

        public async ValueTask<bool> TryHandleAsync(
            HttpContext context, Exception exception, CancellationToken cancellationToken) {
            if (exception is JourneyValidationException validation) {
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                await context.Response.WriteAsJsonAsync(new {
                    message = validation.Message,
                    errors = validation.Errors
                });
                return true;
            }

            string messageKey;
            if (exception is JourneyNotFoundException) {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                messageKey = "JourneyNotFound";
            } else if (exception is JourneyConcurrentUpdateException) {
                context.Response.StatusCode = StatusCodes.Status409Conflict;
                messageKey = "JourneyConcurrentUpdate";
            } else {
                m_logger.LogError(exception, "Unexpected request error. Trace ID: {TraceId}", context.TraceIdentifier);
                context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                messageKey = "Unexpected";
            }

            await context.Response.WriteAsJsonAsync(new { message = s_messages.GetString(messageKey) });
            return true;
        }
    }
}
