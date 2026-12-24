using DayInFocus.Service.Auth.Interfaces;
using DayInFocus.Domain.ResponseModel;
using DayInFocus.Domain.DTO.Response.Auth;
using DayInFocusAPI.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DayInFocusAPI.Controllers
{
    [ApiController]
    [Route("api/account")]
    [Authorize]
    public class AccountController : ControllerBase
    {
        private readonly ICurrentUserService _currentUser;

        public AccountController(ICurrentUserService currentUser)
        {
            _currentUser = currentUser;
        }

        [HttpGet("me")]
        public IActionResult Me()
        {
            return this.ToActionResult(CreatorResponse.Ok(new CurrentUserResponse
            {
                UserName = _currentUser.UserName,
                Role = _currentUser.Role,
            }));
        }
    }
}