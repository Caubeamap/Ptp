using Ptp.Business.Dtos;

namespace Ptp.Business.Services {
    public interface ILookupService {
        Task<List<CountryDto>> GetCountriesAsync();
        Task<List<PlaceDto>> GetPlacesByCountryIdAsync(int countryId);
        Task<List<CurrencyDto>> GetCurrenciesAsync();
    }
}
