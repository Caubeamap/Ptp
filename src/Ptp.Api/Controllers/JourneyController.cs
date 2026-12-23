using Microsoft.AspNetCore.Mvc;
using Ptp.Business.Dtos;
using Ptp.Business.Services;
using Ptp.Data.Models;

namespace Ptp.Api.Controllers {
    [ApiController]
    [Route("api/journeys")]
    public class JourneyController : ControllerBase {
        private readonly IJourneyService m_journeyService;

        public JourneyController(IJourneyService journeyService) {
            m_journeyService = journeyService;
        }

        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<JourneyPage>> GetList([FromQuery] JourneySearch search) {
            var page = await m_journeyService.GetListAsync(search);
            return Ok(page);
        }

        [HttpGet("{id:int}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<JourneyDetails>> GetById(int id) {
            var journey = await m_journeyService.GetByIdAsync(id);
            return Ok(journey);
        }

        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<JourneyDetails>> Create(JourneyRequest request) {
            var journey = await m_journeyService.CreateAsync(request);
            return CreatedAtAction(nameof(GetById), new { id = journey.Id }, journey);
        }

        [HttpPut("{id:int}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<JourneyDetails>> Update(int id, UpdateJourneyRequest request) {
            var journey = await m_journeyService.UpdateAsync(id, request);
            return Ok(journey);
        }
    }
}
