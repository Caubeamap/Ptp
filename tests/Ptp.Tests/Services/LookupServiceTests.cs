using NSubstitute;
using Ptp.Business.Services;
using Ptp.Data.Entities;
using Ptp.Data.Repositories;
using Ptp.Tests.Mappings;

namespace Ptp.Tests.Services {
    public class LookupServiceTests {
        private ILookupRepository m_repository = null!;
        private LookupService m_service = null!;

        [SetUp]
        public void SetUp() {
            m_repository = Substitute.For<ILookupRepository>();
            m_service = new LookupService(m_repository, TestMapper.Instance);
        }

        [Test]
        public async Task GetCountriesReturnsCountryIdsAndNames() {
            m_repository.GetCountriesAsync().Returns(new List<Country> { new Country { Id = 3, Name = "Japan" } });

            var countries = await m_service.GetCountriesAsync();

            Assert.That(countries.Single().Id, Is.EqualTo(3));
            Assert.That(countries.Single().Name, Is.EqualTo("Japan"));
        }

        [Test]
        public async Task GetPlacesByCountryIdReturnsPlaceIdsAndNamesForSelectedCountry() {
            var kyoto = new Place { Id = 7, Name = "Kyoto", CountryId = 3 };
            m_repository.GetPlacesByCountryIdAsync(3).Returns(new List<Place> { kyoto });

            var places = await m_service.GetPlacesByCountryIdAsync(3);

            Assert.That(places.Single().Id, Is.EqualTo(7));
            Assert.That(places.Single().Name, Is.EqualTo("Kyoto"));
        }

        [Test]
        public async Task GetPlacesByCountryIdForUnknownCountryReturnsEmptyList() {
            m_repository.GetPlacesByCountryIdAsync(99).Returns(new List<Place>());

            var places = await m_service.GetPlacesByCountryIdAsync(99);

            Assert.That(places, Is.Empty);
        }

        [Test]
        public async Task GetCurrenciesReturnsCurrencyIdsAndCodes() {
            m_repository.GetCurrenciesAsync().Returns(new List<Currency> { new Currency { Id = 2, Code = "EUR" } });

            var currencies = await m_service.GetCurrenciesAsync();

            Assert.That(currencies.Single().Id, Is.EqualTo(2));
            Assert.That(currencies.Single().Code, Is.EqualTo("EUR"));
        }
    }
}
