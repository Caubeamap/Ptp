using System.Globalization;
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
        private const string DURATION_FIELD = "Duration";
        private const string SELECTION_FIELD = "Selection";

        private static readonly string[] s_statusNames = Enum.GetNames<JourneyStatus>();

        public static void ValidateSearch(JourneySearchDto search, IEnumerable<string> sortableColumns) {
            var errors = new Dictionary<string, string>();
            search.Status = search.Status?.Trim();
            if (IsInvalidStatus(search.Status)) {
                errors.Add(nameof(search.Status), JourneyMessages.InvalidStatus);
            }

            ValidateAmount(search.AmountFrom, nameof(search.AmountFrom), errors);
            ValidateAmount(search.AmountTo, nameof(search.AmountTo), errors);
            if (search.AmountFrom > search.AmountTo) {
                errors.TryAdd(nameof(search.AmountTo), JourneyMessages.InvalidRange);
            }

            if (search.StartDateFrom > search.StartDateTo) {
                errors.Add(nameof(search.StartDateTo), JourneyMessages.InvalidRange);
            }

            if (search.EndDateFrom > search.EndDateTo) {
                errors.Add(nameof(search.EndDateTo), JourneyMessages.InvalidRange);
            }

            if (search.Page < 1) {
                errors.Add(nameof(search.Page), JourneyMessages.InvalidPage);
            }

            if (search.PageSize < 1 || search.PageSize > MAX_PAGE_SIZE) {
                errors.Add(nameof(search.PageSize), string.Format(JourneyMessages.InvalidPageSize, MAX_PAGE_SIZE));
            }

            if (string.IsNullOrEmpty(search.SortBy) || !sortableColumns.Contains(search.SortBy)) {
                errors.Add(nameof(search.SortBy), JourneyMessages.InvalidSortColumn);
            }

            if (search.Direction is not ("asc" or "desc")) {
                errors.Add(nameof(search.Direction), JourneyMessages.InvalidSortDirection);
            }

            ThrowIfInvalid(errors);
        }

        public static void ValidateForDelete(DeleteJourneyItemDto[] items) {
            var errors = new Dictionary<string, string>();
            if (items.Length == 0 || items.Any(item => item == null)
                || items.DistinctBy(item => item.Id).Count() != items.Length) {
                errors.Add(SELECTION_FIELD, JourneyMessages.InvalidJourneySelection);
            } else {
                foreach (var item in items) {
                    ValidateRowVersion(item.RowVersion, errors);
                }
            }

            ThrowIfInvalid(errors);
        }

        private static void ValidateRowVersion(byte[]? rowVersion, Dictionary<string, string> errors) {
            if (rowVersion?.Length != ROW_VERSION_LENGTH) {
                errors.TryAdd(nameof(Journey.RowVersion), JourneyMessages.InvalidRowVersion);
            }
        }

        // Also fills in the default duration when both values are missing and the dates are valid.
        public static async Task ValidateForSaveAsync(JourneyRequestDto request, ILookupRepository lookupRepository,
            bool isUpdate, byte[]? rowVersion = null) {
            request.Status = request.Status?.Trim();
            request.PlaceIds = request.PlaceIds?.Distinct().ToArray() ?? Array.Empty<int>();

            var errors = ValidateRequiredFields(request);
            var hasMissingFields = errors.Count > 0;
            ValidateDuration(request, errors);
            ValidateDates(request, errors);
            ValidateStorageLimits(request, errors);

            if (isUpdate) {
                ValidateRowVersion(rowVersion, errors);
            }

            if (request.CountryId is int countryId) {
                if (!await lookupRepository.CountryExistsAsync(countryId)) {
                    errors.Add(nameof(request.CountryId), JourneyMessages.InvalidCountry);
                } else if (request.PlaceIds.Length > 0
                    && !await lookupRepository.PlacesBelongToCountryAsync(countryId, request.PlaceIds)) {
                    errors.Add(nameof(request.PlaceIds), JourneyMessages.InvalidPlaces);
                }
            }

            if (request.CurrencyId is int currencyId && !await lookupRepository.CurrencyExistsAsync(currencyId)) {
                errors.Add(nameof(request.CurrencyId), JourneyMessages.InvalidCurrency);
            }

            ThrowIfInvalid(errors, hasMissingFields);
        }

        private static void ThrowIfInvalid(Dictionary<string, string> errors, bool hasMissingFields = false) {
            if (errors.Count > 0) {
                var summary = hasMissingFields ? JourneyMessages.RequiredSummary : JourneyMessages.InvalidSummary;
                throw new JourneyValidationException(summary, errors);
            }
        }

        private static void ValidateStorageLimits(JourneyRequestDto request, Dictionary<string, string> errors) {
            if (request.Name?.Length > MAX_NAME_LENGTH && !errors.ContainsKey(nameof(request.Name))) {
                var message = FormatMaximumLength(JourneyMessages.Name, MAX_NAME_LENGTH);
                errors.Add(nameof(request.Name), message);
            }

            if (request.Description?.Length > MAX_DESCRIPTION_LENGTH
                && !errors.ContainsKey(nameof(request.Description))) {
                var message = FormatMaximumLength(JourneyMessages.Description, MAX_DESCRIPTION_LENGTH);
                errors.Add(nameof(request.Description), message);
            }

            if (IsInvalidStatus(request.Status)) {
                errors.Add(nameof(request.Status), JourneyMessages.InvalidStatus);
            }

            ValidateAmount(request.Amount, nameof(request.Amount), errors);
        }

        private static bool IsInvalidStatus(string? status) {
            return !string.IsNullOrEmpty(status) && !s_statusNames.Contains(status, StringComparer.OrdinalIgnoreCase);
        }

        private static void ValidateAmount(decimal? amount, string field, Dictionary<string, string> errors) {
            if (amount == null) {
                return;
            }

            var value = amount.Value;
            if (value > MAX_AMOUNT || value < -MAX_AMOUNT || decimal.Round(value, AMOUNT_SCALE) != value) {
                var integerDigits = decimal.Truncate(MAX_AMOUNT).ToString(CultureInfo.InvariantCulture).Length;
                errors.Add(field, string.Format(JourneyMessages.InvalidAmount, integerDigits, AMOUNT_SCALE));
            }
        }

        // BR-002: return all missing fields so the form can highlight them together.
        private static Dictionary<string, string> ValidateRequiredFields(JourneyRequestDto request) {
            var errors = new Dictionary<string, string>();

            if (string.IsNullOrWhiteSpace(request.Name)) {
                errors.Add(nameof(request.Name), FormatRequiredField(JourneyMessages.Name));
            }

            if (string.IsNullOrWhiteSpace(request.Description)) {
                errors.Add(nameof(request.Description), FormatRequiredField(JourneyMessages.Description));
            }

            if (request.CountryId == null) {
                errors.Add(nameof(request.CountryId), FormatRequiredField(JourneyMessages.CountryId));
            }

            if (request.StartDate == null) {
                errors.Add(nameof(request.StartDate), FormatRequiredField(JourneyMessages.StartDate));
            }

            if (string.IsNullOrEmpty(request.Status)) {
                errors.Add(nameof(request.Status), FormatRequiredField(JourneyMessages.Status));
            }

            return errors;
        }

        private static string FormatRequiredField(string label) {
            return string.Format(JourneyMessages.RequiredField, label);
        }

        private static string FormatMaximumLength(string label, int maxLength) {
            return string.Format(JourneyMessages.MaximumLength, label, maxLength);
        }

        // BR-004: Check each supplied value and compare them only when both are present.
        private static void ValidateDuration(JourneyRequestDto request, Dictionary<string, string> errors) {
            var day = request.DurationDay;
            var night = request.DurationNight;

            if (day <= 0 || night <= 0) {
                errors.Add(DURATION_FIELD, JourneyMessages.DurationMustBePositive);
                return;
            }

            if (day != null && night != null && Math.Abs(day.Value - night.Value) > 1) {
                errors.Add(DURATION_FIELD, JourneyMessages.InvalidDuration);
            }
        }

        private static void ValidateDates(JourneyRequestDto request, Dictionary<string, string> errors) {
            if (request.StartDate == null || request.EndDate == null) {
                return;
            }

            // BR-003: Only a valid date range can be used to check or initialize duration.
            if (request.EndDate <= request.StartDate) {
                errors.Add(nameof(request.EndDate), JourneyMessages.EndDateMustFollowStartDate);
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
                errors.Add(nameof(request.DurationDay), JourneyMessages.DurationDayExceedsDateRange);
            }

            if (request.DurationNight > maximum) {
                errors.Add(nameof(request.DurationNight), JourneyMessages.DurationNightExceedsDateRange);
            }
        }

        // BR-006: Keep any duration entered by the user.
        private static void InitializeDuration(JourneyRequestDto request, int dateDifference) {
            if (request.DurationDay == null && request.DurationNight == null) {
                request.DurationDay = dateDifference + 1;
                request.DurationNight = dateDifference;
            }
        }
    }
}
