using Microsoft.AspNetCore.Mvc;
using Ptp.Business.Dtos;
using Ptp.Business.Services;

namespace Ptp.Api.Controllers {
    [ApiController]
    [Route("api/journeys")]
    public class JourneyController : ControllerBase {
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
        public async Task<ActionResult<JourneyDetailsDto>> Update(int id, UpdateJourneyRequestDto request) {
            var journey = await m_journeyService.UpdateAsync(id, request);
            return Ok(journey);
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id, [FromQuery] byte[]? rowVersion) {
            var item = new DeleteJourneyItemDto { Id = id, RowVersion = rowVersion };
            await m_journeyService.DeleteAsync([item]);
            return NoContent();
        }

        [HttpPost("bulk-delete")]
        public async Task<IActionResult> DeleteSelected(DeleteJourneyItemDto[] items) {
            await m_journeyService.DeleteAsync(items);
            return NoContent();
        }
    }
}
