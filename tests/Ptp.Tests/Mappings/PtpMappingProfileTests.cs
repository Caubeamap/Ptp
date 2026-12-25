using Ptp.Business.Dtos;
using Ptp.Data.Entities;
using Ptp.Data.Enums;

namespace Ptp.Tests.Mappings {
    public class PtpMappingProfileTests {
        [Test]
        public void AllDestinationPropertiesAreMapped() {
            TestMapper.Instance.ConfigurationProvider.AssertConfigurationIsValid();
        }

        [Test]
        public void ListItemIncludesCountryCurrencyStatusAndVersion() {
            var journey = new Journey {
                Country = new Country { Code = "JP", Name = "Japan" },
                Currency = new Currency { Code = "JPY" },
                Status = JourneyStatus.InProgress,
                RowVersion = BitConverter.GetBytes(5L)
            };

            var item = TestMapper.Instance.Map<JourneyListItemDto>(journey);

            Assert.That(item.CountryCode, Is.EqualTo("JP"));
            Assert.That(item.CountryName, Is.EqualTo("Japan"));
            Assert.That(item.CurrencyCode, Is.EqualTo("JPY"));
            Assert.That(item.Status, Is.EqualTo("InProgress"));
            Assert.That(item.RowVersion, Is.EqualTo(journey.RowVersion));
        }

        [Test]
        public void ListItemWithoutCurrencyHasNoCurrencyCode() {
            var item = TestMapper.Instance.Map<JourneyListItemDto>(new Journey());

            Assert.That(item.CurrencyCode, Is.Null);
        }
    }
}
