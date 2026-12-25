using Microsoft.AspNetCore.Mvc;
using Ptp.Business.Localization;

namespace Ptp.Api.ExceptionHandlers {
    internal static class InvalidRequestHandler {
        // ASP.NET Core detects invalid query and JSON values before the controller runs.
        public static IActionResult CreateResponse(ActionContext context) {
            var errors = new Dictionary<string, string>();
            var method = context.HttpContext.Request.Method;
            var fromQuery = HttpMethods.IsGet(method) || HttpMethods.IsDelete(method);
            foreach (var entry in context.ModelState) {
                if (entry.Value.Errors.Count == 0) {
                    continue;
                }

                var field = fromQuery ? entry.Key : GetJsonFieldName(entry.Key);
                if (field.Length > 0) {
                    field = char.ToUpperInvariant(field[0]) + field.Substring(1);
                    errors[field] = Messages.InvalidValue;
                }
            }

            return new BadRequestObjectResult(new {
                message = Messages.InvalidRequest,
                errors
            });
        }

        // Use the first property name for both $.placeIds[0] and $[0].rowVersion.
        private static string GetJsonFieldName(string jsonPath) {
            var separator = jsonPath.IndexOf('.');
            if (!jsonPath.StartsWith('$') || separator < 0) {
                return string.Empty;
            }

            var path = jsonPath.Substring(separator + 1);
            return path.Split('[', '.')[0];
        }
    }
}
