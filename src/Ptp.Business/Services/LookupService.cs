using Ptp.Business.Dtos;
using Ptp.Data.Repositories;

namespace Ptp.Business.Services {
    public class LookupService : ILookupService {
        private readonly ILookupRepository m_lookupRepository;

        public LookupService(ILookupRepository lookupRepository) {
            m_lookupRepository = lookupRepository;
        }

        public async Task<List<CountryDto>> GetCountriesAsync() {
            var countries = await m_lookupRepository.GetCountriesAsync();

            return countries.Select(country => new CountryDto {
                Id = country.Id,
                Name = country.Name
            }).ToList();
        }

        public async Task<List<PlaceDto>> GetPlacesByCountryIdAsync(int countryId) {
            var places = await m_lookupRepository.GetPlacesByCountryIdAsync(countryId);

            return places.Select(place => new PlaceDto {
                Id = place.Id,
                Name = place.Name
            }).ToList();
        }

        public async Task<List<CurrencyDto>> GetCurrenciesAsync() {
            var currencies = await m_lookupRepository.GetCurrenciesAsync();

            return currencies.Select(currency => new CurrencyDto {
                Id = currency.Id,
                Code = currency.Code
            }).ToList();
        }
    }
}
