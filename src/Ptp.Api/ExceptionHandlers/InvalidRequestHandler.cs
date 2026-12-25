using Microsoft.AspNetCore.Mvc;
using Ptp.Business.Localization;

namespace Ptp.Api.ExceptionHandlers {
    internal static class InvalidRequestHandler {
        // ASP.NET Core detects invalid query and JSON values before the controller runs.
        public static IActionResult CreateResponse(ActionContext context) {
            var errors = new Dictionary<string, string>();
            foreach (var entry in context.ModelState) {
                if (entry.Value.Errors.Count == 0) {
                    continue;
                }

                var field = HttpMethods.IsGet(context.HttpContext.Request.Method) ? entry.Key : GetFieldName(entry.Key);
                if (field.Length > 0) {
                    errors[field] = Messages.InvalidValue;
                }
            }

            return new BadRequestObjectResult(new {
                message = Messages.InvalidRequest,
                errors
            });
        }

        // Both $.placeIds[0] and $[0].rowVersion use the first property name as the error key.
        private static string GetFieldName(string jsonPath) {
            var separator = jsonPath.IndexOf('.');
            if (!jsonPath.StartsWith('$') || separator < 0) {
                return string.Empty;
            }

            var path = jsonPath.Substring(separator + 1);
            var field = path.Split('[', '.')[0];
            if (field.Length == 0) {
                return string.Empty;
            }

            return char.ToUpperInvariant(field[0]) + field.Substring(1);
        }
    }
}
