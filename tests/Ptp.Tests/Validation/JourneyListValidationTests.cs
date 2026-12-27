using Ptp.Business.Dtos;
using Ptp.Business.Exceptions;
using Ptp.Business.Localization;
using Ptp.Business.Validation;

namespace Ptp.Tests.Validation {
    public class JourneyListValidationTests {
        [Test]
        public void ValidateSearchWithUnknownStatusAndReversedRangesReportsAllErrors() {
            var from = new DateOnly(2027, 1, 10);
            var search = new JourneySearchDto {
                Status = "Cancelled",
                AmountFrom = 10,
                AmountTo = 5,
                StartDateFrom = from,
                StartDateTo = from.AddDays(-1),
                EndDateFrom = from,
                EndDateTo = from.AddDays(-1)
            };

            var error = Assert.Throws<JourneyValidationException>(() =>
                JourneyValidator.ValidateSearch(search, ["startDate"]));

            Assert.That(error!.Errors, Is.EqualTo(new Dictionary<string, string> {
                ["Status"] = Messages.InvalidStatus,
                ["AmountTo"] = Messages.InvalidRange,
                ["StartDateTo"] = Messages.InvalidRange,
                ["EndDateTo"] = Messages.InvalidRange
            }));
        }

        [Test]
        public void ValidateSearchWithReversedAmountRangePreservesPrecisionError() {
            var search = new JourneySearchDto { AmountFrom = 10, AmountTo = 5.123m };

            var error = Assert.Throws<JourneyValidationException>(() =>
                JourneyValidator.ValidateSearch(search, ["startDate"]));

            Assert.That(error!.Errors["AmountTo"], Is.EqualTo(string.Format(Messages.InvalidAmount, 16, 2)));
        }

        [Test]
        public void ValidateForDeleteWithEmptySelectionReportsSelectionError() {
            var error = Assert.Throws<JourneyValidationException>(() => JourneyValidator.ValidateForDelete([]));

            Assert.That(error!.Errors["Selection"], Is.EqualTo(Messages.InvalidJourneySelection));
        }

        [Test]
        public void ValidateForDeleteRejectsDuplicateIdsEvenWithDifferentVersions() {
            var first = new DeleteJourneyItemDto { Id = 1, RowVersion = BitConverter.GetBytes(1L) };
            var second = new DeleteJourneyItemDto { Id = 1, RowVersion = BitConverter.GetBytes(2L) };

            var error = Assert.Throws<JourneyValidationException>(() =>
                JourneyValidator.ValidateForDelete([first, second]));

            Assert.That(error!.Errors["Selection"], Is.EqualTo(Messages.InvalidJourneySelection));
        }

        [Test]
        public void ValidateForDeleteWithMultipleInvalidVersionsReportsOneVersionError() {
            var first = new DeleteJourneyItemDto { Id = 1 };
            var second = new DeleteJourneyItemDto { Id = 2, RowVersion = [1] };

            var error = Assert.Throws<JourneyValidationException>(() =>
                JourneyValidator.ValidateForDelete([first, second]));

            Assert.That(error!.Errors, Has.Count.EqualTo(1));
            Assert.That(error.Errors["RowVersion"], Is.EqualTo(Messages.InvalidRowVersion));
        }
    }
}
