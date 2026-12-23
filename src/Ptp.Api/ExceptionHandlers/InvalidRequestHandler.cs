using System.Resources;
using Microsoft.AspNetCore.Mvc;

namespace Ptp.Api.ExceptionHandlers {
    internal static class InvalidRequestHandler {
        private const string JSON_PATH_PREFIX = "$.";
        private static readonly ResourceManager s_messages = new ResourceManager(typeof(InvalidRequestHandler));

        // ASP.NET Core detects invalid query and JSON values before the controller runs.
        public static IActionResult CreateResponse(ActionContext context) {
            var errors = new Dictionary<string, string>();
            foreach (var entry in context.ModelState) {
                if (entry.Value.Errors.Count == 0) {
                    continue;
                }

                var field = HttpMethods.IsGet(context.HttpContext.Request.Method) ? entry.Key : GetFieldName(entry.Key);
                if (field.Length > 0) {
                    errors[field] = s_messages.GetString("InvalidValue")!;
                }
            }

            return new BadRequestObjectResult(new {
                message = s_messages.GetString("InvalidRequest"),
                errors
            });
        }

        // Match the field names from JourneyValidator, e.g. $.placeIds[0] becomes PlaceIds.
        private static string GetFieldName(string jsonPath) {
            if (!jsonPath.StartsWith(JSON_PATH_PREFIX, StringComparison.Ordinal)) {
                return string.Empty;
            }

            var path = jsonPath.Substring(JSON_PATH_PREFIX.Length);
            var field = path.Split('[', '.')[0];
            if (field.Length == 0) {
                return string.Empty;
            }

            return char.ToUpperInvariant(field[0]) + field.Substring(1);
        }
    }
}
