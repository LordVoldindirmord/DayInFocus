using DayInFocus.Domain.Attributes;
using DayInFocus.Domain.DTO.Request.News;
using DayInFocus.Service.News.Interfaces;
using DayInFocusAPI.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DayInFocusAPI.Controllers
{
    [Authorize]
    [Route("api/news")]
    [ApiController]
    public class NewsController : ControllerBase
    {
        private readonly INewsService _newsService;

        public NewsController(INewsService newsService)
        {
            _newsService = newsService;
        }

        [HttpGet]
        public async Task<IActionResult> GetFeed(
            [FromQuery] NewsFeedQuery request,
            CancellationToken cancellationToken)
        {
            var response = await _newsService.GetFeedAsync(
                request,
                cancellationToken
            );

            return this.ToActionResult(response);
        }

        [HttpPut("{articleId}/feedback")]
        public async Task<IActionResult> SetFeedback(
            [FromRoute]
            [NotEmptyGuid(ErrorMessage = "Идентификатор публикации должен быть непустым")]
            Guid articleId,
            [FromBody] SetNewsFeedbackRequest request,
            CancellationToken cancellationToken)
        {
            var response = await _newsService.SetFeedbackAsync(
                articleId,
                request,
                cancellationToken
            );

            return this.ToActionResult(response);
        }

        [HttpPost("personalization/reset")]
        public async Task<IActionResult> ResetPersonalization(CancellationToken cancellationToken)
        {
            var response = await _newsService.ResetPersonalizationAsync(cancellationToken);

            return this.ToActionResult(response);
        }
    }
}