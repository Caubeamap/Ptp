using Microsoft.EntityFrameworkCore;
using Ptp.Data.Entities;

namespace Ptp.Data.Repositories {
    public class LookupRepository : ILookupRepository {
        private readonly PtpDbContext m_dbContext;

        public LookupRepository(PtpDbContext dbContext) {
            m_dbContext = dbContext;
        }

        public Task<List<Country>> GetCountriesAsync() {
            return m_dbContext.Countries
                .AsNoTracking()
                .OrderBy(country => country.Name)
                .ThenBy(country => country.Id)
                .ToListAsync();
        }

        public Task<List<Place>> GetPlacesByCountryIdAsync(int countryId) {
            return m_dbContext.Places
                .AsNoTracking()
                .Where(place => place.CountryId == countryId)
                .OrderBy(place => place.Name)
                .ThenBy(place => place.Id)
                .ToListAsync();
        }

        public Task<List<Currency>> GetCurrenciesAsync() {
            return m_dbContext.Currencies
                .AsNoTracking()
                .OrderBy(currency => currency.Code)
                .ToListAsync();
        }

        public Task<bool> CountryExistsAsync(int countryId) {
            return m_dbContext.Countries.AnyAsync(country => country.Id == countryId);
        }

        public Task<bool> CurrencyExistsAsync(int currencyId) {
            return m_dbContext.Currencies.AnyAsync(currency => currency.Id == currencyId);
        }

        public async Task<bool> PlacesBelongToCountryAsync(int countryId, int[] placeIds) {
            var matchingCount = await m_dbContext.Places
                .Where(place => place.CountryId == countryId && placeIds.Contains(place.Id))
                .CountAsync();

            return matchingCount == placeIds.Length;
        }
    }
}
