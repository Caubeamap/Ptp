using System.Buffers.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using Ptp.Business.Dtos;
using Ptp.Business.Services;

namespace Ptp.Api.Controllers {
    [ApiController]
    [Route("api/journeys")]
    public class JourneyController : ControllerBase {
        private const string IF_MATCH_HEADER = "If-Match";

        private readonly IJourneyService m_journeyService;

        public JourneyController(IJourneyService journeyService) {
            m_journeyService = journeyService;
        }

        [HttpGet]
        public async Task<ActionResult<JourneyPageDto>> GetList([FromQuery] JourneySearchDto request) {
            var page = await m_journeyService.GetListAsync(request);
            return Ok(page);
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<JourneyDetailsDto>> GetById(int id) {
            var journey = await m_journeyService.GetByIdAsync(id);
            return Ok(journey);
        }

        [HttpPost]
        public async Task<ActionResult<JourneyDetailsDto>> Create(JourneyRequestDto request) {
            var journey = await m_journeyService.CreateAsync(request);
            return CreatedAtAction(nameof(GetById), new { id = journey.Id }, journey);
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult<JourneyDetailsDto>> Update(int id, JourneyRequestDto request,
            [FromHeader(Name = IF_MATCH_HEADER)] string? ifMatch) {
            var journey = await m_journeyService.UpdateAsync(id, request, ParseRowVersion(ifMatch));
            return Ok(journey);
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id, [FromHeader(Name = IF_MATCH_HEADER)] string? ifMatch) {
            var item = new DeleteJourneyItemDto { Id = id, RowVersion = ParseRowVersion(ifMatch) };
            await m_journeyService.DeleteAsync([item]);
            return NoContent();
        }

        [HttpPost("bulk-delete")]
        public async Task<IActionResult> DeleteSelected(DeleteJourneyItemDto[] items) {
            await m_journeyService.DeleteAsync(items);
            return NoContent();
        }

        private static byte[]? ParseRowVersion(string? ifMatch) {
            // Require one strong, quoted version from the selected row.
            if (!EntityTagHeaderValue.TryParse(ifMatch, out var tag) || tag.IsWeak || tag == EntityTagHeaderValue.Any) {
                return null;
            }

            var value = HeaderUtilities.RemoveQuotes(tag.Tag).ToString();
            return Base64.IsValid(value) ? Convert.FromBase64String(value) : null;
        }
    }
}
