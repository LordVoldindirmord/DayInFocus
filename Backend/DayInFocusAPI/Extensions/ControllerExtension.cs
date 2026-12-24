using DayInFocus.Domain.Enum;
using DayInFocus.Domain.ResponseModel;
using Microsoft.AspNetCore.Mvc;

namespace DayInFocusAPI.Extensions
{
    /// <summary>
    /// Расширение для контроллера
    /// </summary>
    public static class ControllerExtension
    {
        /// <summary>
        /// Преобразует InternalResponse&lt;T&gt; в соответствующий HTTP-ответ
        /// </summary>
        public static IActionResult ToActionResult<T>(this ControllerBase controller, InternalResponse<T> response)
        {
            if (response.StatusCode == StatusCode.TooManyRequests && response.RetryAfterSeconds.HasValue)
                controller.Response.Headers.RetryAfter = response.RetryAfterSeconds.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);

            return response.StatusCode switch
            {
                StatusCode.OK => controller.Ok(response.GetApiResponse()),
                StatusCode.Created => controller.Created(string.Empty, response.GetApiResponse()),
                StatusCode.NoContent => controller.NoContent(),
                StatusCode.BadRequest => controller.BadRequest(response.GetApiResponse()),
                StatusCode.Unauthorized => controller.Unauthorized(response.GetApiResponse()),
                StatusCode.Forbidden => controller.StatusCode(403, response.GetApiResponse()),
                StatusCode.NotFound => controller.NotFound(response.GetApiResponse()),
                StatusCode.Conflict => controller.Conflict(response.GetApiResponse()),
                StatusCode.TooManyRequests => controller.StatusCode(429, response.GetApiResponse()),
                StatusCode.InternalServerError => controller.StatusCode(500, response.GetApiResponse()),
                _ => controller.StatusCode(500, response.GetApiResponse())
            };
        }
    }
}