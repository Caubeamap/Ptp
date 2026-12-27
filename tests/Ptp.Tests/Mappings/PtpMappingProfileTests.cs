using Ptp.Business.Dtos;
using Ptp.Data.Entities;
using Ptp.Data.Enums;

namespace Ptp.Tests.Mappings {
    public class PtpMappingProfileTests {
        [Test]
        public void ValidateMappingProfileFindsNoConfigurationErrors() {
            TestMapper.Instance.ConfigurationProvider.AssertConfigurationIsValid();
        }

        [Test]
        public void MapJourneyListItemsIncludesCountryStatusRowVersionAndOptionalCurrency() {
            var journey = new Journey {
                Country = new Country { Code = "JP", Name = "Japan" },
                Currency = new Currency { Code = "JPY" },
                Status = JourneyStatus.InProgress,
                RowVersion = BitConverter.GetBytes(5L)
            };
            var journeys = new List<Journey> { journey, new Journey() };

            var items = TestMapper.Instance.Map<List<JourneyListItemDto>>(journeys);

            Assert.That(items[0].CountryCode, Is.EqualTo("JP"));
            Assert.That(items[0].CountryName, Is.EqualTo("Japan"));
            Assert.That(items[0].CurrencyCode, Is.EqualTo("JPY"));
            Assert.That(items[0].Status, Is.EqualTo("InProgress"));
            Assert.That(items[0].RowVersion, Is.EqualTo(journey.RowVersion));
            Assert.That(items[1].CurrencyCode, Is.Null);
        }
    }
}
