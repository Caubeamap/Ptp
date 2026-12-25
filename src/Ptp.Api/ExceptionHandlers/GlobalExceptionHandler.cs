using Microsoft.AspNetCore.Diagnostics;
using Ptp.Business.Exceptions;
using Ptp.Business.Localization;

namespace Ptp.Api.ExceptionHandlers {
    public class GlobalExceptionHandler : IExceptionHandler {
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

            string message;
            if (exception is JourneyNotFoundException) {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                message = Messages.JourneyNotFound;
            } else if (exception is JourneyDeletionNotAllowedException) {
                context.Response.StatusCode = StatusCodes.Status409Conflict;
                message = Messages.JourneyDeletionNotAllowed;
            } else if (exception is JourneyConcurrentUpdateException) {
                context.Response.StatusCode = StatusCodes.Status409Conflict;
                if (HttpMethods.IsDelete(context.Request.Method)) {
                    message = Messages.JourneyChangedBeforeDeletion;
                } else if (HttpMethods.IsPost(context.Request.Method)) {
                    message = Messages.JourneySelectionChanged;
                } else {
                    message = Messages.JourneyConcurrentUpdate;
                }
            } else {
                m_logger.LogError(exception, "Unexpected request error. Trace ID: {TraceId}", context.TraceIdentifier);
                context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                message = Messages.Unexpected;
            }

            await context.Response.WriteAsJsonAsync(new { message });
            return true;
        }
    }
}
