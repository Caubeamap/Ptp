using AutoMapper;
using Ptp.Business.Dtos;
using Ptp.Data.Repositories;

namespace Ptp.Business.Services {
    public class LookupService : ILookupService {
        private readonly ILookupRepository m_lookupRepository;
        private readonly IMapper m_mapper;

        public LookupService(ILookupRepository lookupRepository, IMapper mapper) {
            m_lookupRepository = lookupRepository;
            m_mapper = mapper;
        }

        public async Task<List<CountryDto>> GetCountriesAsync() {
            var countries = await m_lookupRepository.GetCountriesAsync();

            return m_mapper.Map<List<CountryDto>>(countries);
        }

        public async Task<List<PlaceDto>> GetPlacesByCountryIdAsync(int countryId) {
            var places = await m_lookupRepository.GetPlacesByCountryIdAsync(countryId);

            return m_mapper.Map<List<PlaceDto>>(places);
        }

        public async Task<List<CurrencyDto>> GetCurrenciesAsync() {
            var currencies = await m_lookupRepository.GetCurrenciesAsync();

            return m_mapper.Map<List<CurrencyDto>>(currencies);
        }
    }
}
