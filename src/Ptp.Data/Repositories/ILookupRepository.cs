using Ptp.Data.Entities;

namespace Ptp.Data.Repositories {
    public interface ILookupRepository {
        Task<List<Country>> GetCountriesAsync();
        Task<List<Place>> GetPlacesByCountryIdAsync(int countryId);
        Task<List<Currency>> GetCurrenciesAsync();
        Task<bool> CountryExistsAsync(int countryId);
        Task<bool> CurrencyExistsAsync(int currencyId);
        Task<bool> PlacesBelongToCountryAsync(int countryId, int[] placeIds);
    }
}
