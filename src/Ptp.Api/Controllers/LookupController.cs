using Microsoft.AspNetCore.Mvc;
using Ptp.Business.Dtos;
using Ptp.Business.Services;

namespace Ptp.Api.Controllers {
    [ApiController]
    [Route("api")]
    public class LookupController : ControllerBase {
        private readonly ILookupService m_lookupService;

        public LookupController(ILookupService lookupService) {
            m_lookupService = lookupService;
        }

        [HttpGet("countries")]
        public async Task<ActionResult<List<CountryDto>>> GetCountries() {
            var countries = await m_lookupService.GetCountriesAsync();
            return Ok(countries);
        }

        [HttpGet("countries/{countryId:int}/places")]
        public async Task<ActionResult<List<PlaceDto>>> GetPlacesByCountryId(int countryId) {
            var places = await m_lookupService.GetPlacesByCountryIdAsync(countryId);
            return Ok(places);
        }

        [HttpGet("currencies")]
        public async Task<ActionResult<List<CurrencyDto>>> GetCurrencies() {
            var currencies = await m_lookupService.GetCurrenciesAsync();
            return Ok(currencies);
        }
    }
}
