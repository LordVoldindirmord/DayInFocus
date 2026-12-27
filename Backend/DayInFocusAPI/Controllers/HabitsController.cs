using DayInFocus.Domain.Attributes;
using DayInFocus.Domain.DTO.Request.Common;
using DayInFocus.Domain.DTO.Request.Habits;
using DayInFocus.Service.Habits.Interfaces;
using DayInFocusAPI.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DayInFocusAPI.Controllers
{
    [Authorize]
    [Route("api/habits")]
    [ApiController]
    public class HabitsController : ControllerBase
    {
        private readonly IHabitService _habitService;

        public HabitsController(IHabitService habitService)
        {
            _habitService = habitService;
        }

        [HttpGet]
        public async Task<IActionResult> GetHabitsForDate(
            [FromQuery] SelectedDateQuery request,
            CancellationToken cancellationToken)
        {
            var response = await _habitService.GetHabitsForDateAsync(
                request,
                cancellationToken
            );

            return this.ToActionResult(response);
        }

        [HttpPost]
        public async Task<IActionResult> CreateHabit(
            [FromBody] CreateHabitRequest request,
            CancellationToken cancellationToken)
        {
            var response = await _habitService.CreateHabitAsync(
                request,
                cancellationToken
            );

            return this.ToActionResult(response);
        }

        [HttpPut("{habitId}/completion")]
        public async Task<IActionResult> SetCompletion(
            [FromRoute, NotEmptyGuid(ErrorMessage = "Идентификатор привычки должен быть непустым")] Guid habitId,
            [FromBody] SetHabitCompletionRequest request,
            CancellationToken cancellationToken)
        {
            var response = await _habitService.SetCompletionAsync(
                habitId,
                request,
                cancellationToken
            );

            return this.ToActionResult(response);
        }

        [HttpGet("history")]
        public async Task<IActionResult> GetHistory(
            [FromQuery] HabitHistoryQuery request,
            CancellationToken cancellationToken)
        {
            var response = await _habitService.GetHistoryAsync(
                request,
                cancellationToken
            );

            return this.ToActionResult(response);
        }
    }
}