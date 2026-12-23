using System.Resources;
using Ptp.Business.Dtos;
using Ptp.Business.Exceptions;
using Ptp.Data.Entities;
using Ptp.Data.Repositories;

namespace Ptp.Business.Validation {
    public static class JourneyValidator {
        // Storage limits from the JOURNEY table.
        private const int MAX_NAME_LENGTH = 200;
        private const int MAX_DESCRIPTION_LENGTH = 2000;
        private const decimal MAX_AMOUNT = 9999999999999999.99m;
        private const int AMOUNT_SCALE = 2;
        private const int ROW_VERSION_LENGTH = 8;
        private const int MAX_PAGE_SIZE = 100;

        private static readonly ResourceManager s_messages = new ResourceManager(typeof(JourneyValidator));
        private static readonly string[] s_statusNames = Enum.GetNames<JourneyStatus>();

        public static void ValidateSearch(JourneySearchDto search) {
            var errors = new Dictionary<string, string>();
            if (search.Page < 1) {
                AddError(errors, nameof(search.Page));
            }

            if (search.PageSize < 1 || search.PageSize > MAX_PAGE_SIZE) {
                AddError(errors, nameof(search.PageSize));
            }

            if (search.SortBy is not ("name" or "description" or "country" or "startDate" or
                "endDate" or "currency" or "amount" or "status")) {
                AddError(errors, nameof(search.SortBy));
            }

            if (search.Direction is not ("asc" or "desc")) {
                AddError(errors, nameof(search.Direction));
            }

            if (errors.Count > 0) {
                throw new JourneyValidationException(GetMessage("InvalidSummary"), errors);
            }
        }

        // Also fills in the default duration when both values are missing and the dates are valid.
        private static Dictionary<string, string> Validate(JourneyRequestDto request, out bool hasMissingFields) {
            var errors = ValidateRequiredFields(request);
            hasMissingFields = errors.Count > 0;
            ValidateDuration(request, errors);
            ValidateDates(request, errors);
            ValidateStorageLimits(request, errors);

            if (request is UpdateJourneyRequestDto update && update.RowVersion?.Length != ROW_VERSION_LENGTH) {
                AddError(errors, nameof(update.RowVersion));
            }

            return errors;
        }

        public static async Task ValidateForSaveAsync(JourneyRequestDto request, ILookupRepository lookupRepository) {
            request.Status = request.Status?.Trim();
            request.PlaceIds = request.PlaceIds?.Distinct().ToArray() ?? Array.Empty<int>();
            var errors = Validate(request, out var hasMissingFields);

            if (request.CountryId is int countryId) {
                if (!await lookupRepository.CountryExistsAsync(countryId)) {
                    AddError(errors, nameof(request.CountryId), "InvalidCountry");
                } else if (request.PlaceIds.Length > 0
                    && !await lookupRepository.PlacesBelongToCountryAsync(countryId, request.PlaceIds)) {
                    AddError(errors, nameof(request.PlaceIds), "InvalidPlaces");
                }
            }

            if (request.CurrencyId is int currencyId && !await lookupRepository.CurrencyExistsAsync(currencyId)) {
                AddError(errors, nameof(request.CurrencyId), "InvalidCurrency");
            }

            if (errors.Count > 0) {
                var summaryKey = hasMissingFields ? "RequiredSummary" : "InvalidSummary";
                throw new JourneyValidationException(GetMessage(summaryKey), errors);
            }
        }

        private static void ValidateStorageLimits(JourneyRequestDto request, Dictionary<string, string> errors) {
            if (request.Name?.Length > MAX_NAME_LENGTH && !errors.ContainsKey(nameof(request.Name))) {
                AddError(errors, nameof(request.Name), "NameTooLong");
            }

            if (request.Description?.Length > MAX_DESCRIPTION_LENGTH
                && !errors.ContainsKey(nameof(request.Description))) {
                AddError(errors, nameof(request.Description), "DescriptionTooLong");
            }

            if (!string.IsNullOrEmpty(request.Status)
                && !s_statusNames.Contains(request.Status, StringComparer.OrdinalIgnoreCase)) {
                AddError(errors, nameof(request.Status), "InvalidStatus");
            }

            if (request.Amount != null) {
                var amount = request.Amount.Value;
                if (amount > MAX_AMOUNT || amount < -MAX_AMOUNT || decimal.Round(amount, AMOUNT_SCALE) != amount) {
                    AddError(errors, nameof(request.Amount), "InvalidAmount");
                }
            }
        }

        // BR-002: return all missing fields so the form can highlight them together.
        private static Dictionary<string, string> ValidateRequiredFields(JourneyRequestDto request) {
            var errors = new Dictionary<string, string>();

            var nameMissing = string.IsNullOrWhiteSpace(request.Name);
            if (nameMissing) {
                AddError(errors, nameof(request.Name));
            }

            var descriptionMissing = string.IsNullOrWhiteSpace(request.Description);
            if (descriptionMissing) {
                AddError(errors, nameof(request.Description));
            }

            if (request.CountryId == null) {
                AddError(errors, nameof(request.CountryId));
            }

            if (request.StartDate == null) {
                AddError(errors, nameof(request.StartDate));
            }

            if (string.IsNullOrEmpty(request.Status)) {
                AddError(errors, nameof(request.Status));
            }

            return errors;
        }

        // BR-004: Check each supplied value and compare them only when both are present.
        private static void ValidateDuration(JourneyRequestDto request, Dictionary<string, string> errors) {
            var day = request.DurationDay;
            var night = request.DurationNight;

            if (day <= 0 || night <= 0) {
                AddError(errors, "Duration", "DurationMustBePositive");
                return;
            }

            if (day != null && night != null && Math.Abs(day.Value - night.Value) > 1) {
                AddError(errors, "Duration", "DurationInvalid");
            }
        }

        private static void ValidateDates(JourneyRequestDto request, Dictionary<string, string> errors) {
            if (request.StartDate == null || request.EndDate == null) {
                return;
            }

            // BR-003: Only a valid date range can be used to check or initialize duration.
            if (request.EndDate <= request.StartDate) {
                AddError(errors, nameof(request.EndDate));
                return;
            }

            var dateDifference = request.EndDate.Value.DayNumber - request.StartDate.Value.DayNumber;
            ValidateDurationByDates(request, dateDifference + 1, errors);
            InitializeDuration(request, dateDifference);
        }

        // BR-005: Both limits include the start and end dates, even for nights.
        private static void ValidateDurationByDates(JourneyRequestDto request, int maximum,
            Dictionary<string, string> errors) {
            if (request.DurationDay > maximum) {
                AddError(errors, nameof(request.DurationDay));
            }

            if (request.DurationNight > maximum) {
                AddError(errors, nameof(request.DurationNight));
            }
        }

        // BR-006: Keep any duration entered by the user.
        private static void InitializeDuration(JourneyRequestDto request, int dateDifference) {
            if (request.DurationDay == null && request.DurationNight == null) {
                request.DurationDay = dateDifference + 1;
                request.DurationNight = dateDifference;
            }
        }

        private static void AddError(Dictionary<string, string> errors, string field, string? messageKey = null) {
            var key = messageKey ?? field;
            errors.Add(field, GetMessage(key));
        }

        private static string GetMessage(string key) {
            var message = s_messages.GetString(key);
            if (message == null) {
                throw new MissingManifestResourceException(key);
            }

            return message;
        }
    }
}
