using NSubstitute;
using Ptp.Business.Dtos;
using Ptp.Business.Exceptions;
using Ptp.Business.Localization;
using Ptp.Business.Validation;
using Ptp.Data.Repositories;

namespace Ptp.Tests.Validation {
    public class JourneyValidatorTests {
        private ILookupRepository m_lookup = null!;
        private JourneyRequestDto m_request = null!;

        [SetUp]
        public void SetUp() {
            m_lookup = Substitute.For<ILookupRepository>();
            m_lookup.CountryExistsAsync(1).Returns(true);
            m_request = JourneyTestData.CreateRequest<JourneyRequestDto>();
        }

        // BR-002
        [Test]
        [SetUICulture("en")]
        public void ValidateForSaveWithEmptyRequestReportsAllFiveRequiredFields() {
            m_request = new JourneyRequestDto();

            var error = GetValidationError();

            Assert.That(error.Message, Is.EqualTo(Messages.RequiredSummary));
            Assert.That(error.Errors.Keys, Is.EquivalentTo(new[] {
                "Name", "Description", "CountryId", "StartDate", "Status"
            }));
            Assert.That(error.Errors["CountryId"], Is.EqualTo("Country is required."));
        }

        [Test]
        [SetUICulture("fr")]
        public void ValidateForSaveInFrenchReportsMissingAndInvalidFieldsTogether() {
            m_request.Name = "  ";
            m_request.EndDate = m_request.StartDate;
            m_request.CountryId = 99;
            m_request.CurrencyId = 97;

            var error = GetValidationError();

            Assert.That(error.Message, Is.EqualTo(Messages.RequiredSummary));
            Assert.That(error.Errors, Is.EqualTo(new Dictionary<string, string> {
                ["Name"] = "Le nom est obligatoire.",
                ["EndDate"] = Messages.EndDateMustFollowStartDate,
                ["CountryId"] = Messages.InvalidCountry,
                ["CurrencyId"] = Messages.InvalidCurrency
            }));
        }

        [Test]
        public async Task ValidateForSaveWithOnlyRequiredFieldsSkipsOptionalLookups() {
            await JourneyValidator.ValidateForSaveAsync(m_request, m_lookup);

            Assert.That(m_request.PlaceIds, Is.Empty);
            Assert.That(m_request.DurationDay, Is.Null);
            Assert.That(m_request.DurationNight, Is.Null);
            await m_lookup.DidNotReceive().PlacesBelongToCountryAsync(Arg.Any<int>(), Arg.Any<int[]>());
            await m_lookup.DidNotReceive().CurrencyExistsAsync(Arg.Any<int>());
        }

        // BR-003
        [TestCase(9)]
        [TestCase(10)]
        public void ValidateForSaveRejectsEndDateOnOrBeforeStartDate(int endDay) {
            m_request.EndDate = new DateOnly(2027, 1, endDay);

            var error = GetValidationError();

            Assert.That(error.Errors["EndDate"], Is.EqualTo(Messages.EndDateMustFollowStartDate));
            Assert.That(m_request.DurationDay, Is.Null);
            Assert.That(m_request.DurationNight, Is.Null);
        }

        // BR-004
        [TestCase(0, null)]
        [TestCase(null, -1)]
        [TestCase(-1, 0)]
        public void ValidateForSaveWithNonPositiveDurationReportsOneDurationError(int? days, int? nights) {
            m_request.DurationDay = days;
            m_request.DurationNight = nights;

            var error = GetValidationError();

            Assert.That(error.Errors, Has.Count.EqualTo(1));
            Assert.That(error.Errors["Duration"], Is.EqualTo(Messages.DurationMustBePositive));
        }

        [TestCase(3, 1)]
        [TestCase(1, 3)]
        public void ValidateForSaveRejectsDaysAndNightsThatDifferByMoreThanOne(int days, int nights) {
            m_request.DurationDay = days;
            m_request.DurationNight = nights;

            var error = GetValidationError();

            Assert.That(error.Errors["Duration"], Is.EqualTo(Messages.InvalidDuration));
        }

        // BR-005
        [Test]
        public void ValidateForSaveWithExcessDurationReportsBothDayAndNightErrors() {
            m_request.EndDate = new DateOnly(2027, 1, 12);
            m_request.DurationDay = 4;
            m_request.DurationNight = 4;

            var error = GetValidationError();

            Assert.That(error.Errors["DurationDay"], Is.EqualTo(Messages.DurationDayExceedsDateRange));
            Assert.That(error.Errors["DurationNight"], Is.EqualTo(Messages.DurationNightExceedsDateRange));
        }

        // BR-006
        [TestCase(3, null)]
        [TestCase(null, 1)]
        [TestCase(2, 1)]
        [TestCase(3, 3)]
        public async Task ValidateForSaveWithBothDatesPreservesSuppliedDuration(int? days, int? nights) {
            m_request.EndDate = new DateOnly(2027, 1, 12);
            m_request.DurationDay = days;
            m_request.DurationNight = nights;

            await JourneyValidator.ValidateForSaveAsync(m_request, m_lookup);

            Assert.That(m_request.DurationDay, Is.EqualTo(days));
            Assert.That(m_request.DurationNight, Is.EqualTo(nights));
        }

        [TestCase("1")]
        [TestCase("Unknown")]
        public void ValidateForSaveRejectsUnknownOrNumericStatus(string status) {
            m_request.Status = status;

            var error = GetValidationError();

            Assert.That(error.Message, Is.EqualTo(Messages.InvalidSummary));
            Assert.That(error.Errors["Status"], Is.EqualTo(Messages.InvalidStatus));
        }

        [Test]
        public async Task ValidateForSaveAtStorageLimitsAcceptsValuesAndTrimsStatus() {
            m_request.Name = new string('n', 200);
            m_request.Description = new string('d', 2000);
            m_request.Amount = 9999999999999999.99m;
            m_request.Status = " InProgress ";

            await JourneyValidator.ValidateForSaveAsync(m_request, m_lookup);

            Assert.That(m_request.Status, Is.EqualTo("InProgress"));
        }

        [Test]
        public void ValidateForSaveAboveStorageLimitsReportsAllowedSizes() {
            m_request.Name = new string('n', 201);
            m_request.Description = new string('d', 2001);
            m_request.Amount = 10000000000000000m;

            var error = GetValidationError();

            Assert.That(error.Errors["Name"], Is.EqualTo(string.Format(Messages.MaximumLength, Messages.Name, 200)));
            var descriptionError = string.Format(Messages.MaximumLength, Messages.Description, 2000);
            Assert.That(error.Errors["Description"], Is.EqualTo(descriptionError));
            Assert.That(error.Errors["Amount"], Is.EqualTo(string.Format(Messages.InvalidAmount, 16, 2)));
        }

        [Test]
        public void ValidateForSaveRejectsAmountsWithMoreThanTwoDecimalPlaces() {
            m_request.Amount = 1.234m;

            var error = GetValidationError();

            Assert.That(error.Errors["Amount"], Is.EqualTo(string.Format(Messages.InvalidAmount, 16, 2)));
        }

        [TestCase(null)]
        [TestCase(7)]
        [TestCase(9)]
        public void ValidateForSaveOnUpdateRequiresEightByteRowVersion(int? length) {
            var request = JourneyTestData.CreateRequest<UpdateJourneyRequestDto>();
            request.RowVersion = length.HasValue ? new byte[length.Value] : null;

            var error = Assert.ThrowsAsync<JourneyValidationException>(() =>
                JourneyValidator.ValidateForSaveAsync(request, m_lookup));

            Assert.That(error!.Errors["RowVersion"], Is.EqualTo(Messages.InvalidRowVersion));
        }

        private JourneyValidationException GetValidationError() {
            return Assert.ThrowsAsync<JourneyValidationException>(() =>
                JourneyValidator.ValidateForSaveAsync(m_request, m_lookup))!;
        }
    }
}
