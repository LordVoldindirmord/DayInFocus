using DayInFocus.Domain.DTO.Request.Common;
using DayInFocus.Domain.DTO.Request.Entertainment;
using DayInFocus.Service.Entertainment.Interfaces;
using DayInFocusAPI.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DayInFocusAPI.Controllers
{
    [ApiController]
    [Route("api/entertainment")]
    [Authorize]
    public class EntertainmentController : ControllerBase
    {
        private readonly IEntertainmentService _entertainmentService;

        public EntertainmentController(IEntertainmentService entertainmentService)
        {
            _entertainmentService = entertainmentService;
        }

        [HttpGet("daily")]
        public async Task<IActionResult> GetDailyEntertainment(
            [FromQuery] SelectedDateQuery query,
            CancellationToken cancellationToken)
        {
            var response = await _entertainmentService.GetDailyEntertainmentAsync(
                query,
                cancellationToken
            );

            return this.ToActionResult(response);
        }

        [HttpGet("tarot/last")]
        public async Task<IActionResult> GetLastTarotDraw(
            [FromQuery] SelectedDateQuery query,
            CancellationToken cancellationToken)
        {
            var response = await _entertainmentService.GetLastTarotDrawAsync(
                query,
                cancellationToken
            );

            return this.ToActionResult(response);
        }

        [HttpPost("tarot/draw")]
        public async Task<IActionResult> DrawTarot(
            [FromBody] DrawTarotRequest request,
            CancellationToken cancellationToken)
        {
            var response = await _entertainmentService.DrawTarotAsync(
                request,
                cancellationToken
            );

            return this.ToActionResult(response);
        }

        [HttpGet("dice/last")]
        public async Task<IActionResult> GetLastDiceRoll(CancellationToken cancellationToken)
        {
            var response = await _entertainmentService.GetLastDiceRollAsync(cancellationToken);

            return this.ToActionResult(response);
        }

        [HttpPost("dice/roll")]
        public async Task<IActionResult> RollDice(CancellationToken cancellationToken)
        {
            var response = await _entertainmentService.RollDiceAsync(cancellationToken);

            return this.ToActionResult(response);
        }
    }
}