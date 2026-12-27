using DayInFocus.Service.Account.Interfaces;
using DayInFocus.Service.Auth.Interfaces;
using DayInFocus.Domain.ResponseModel;
using DayInFocus.Domain.DTO.Response.Auth;
using DayInFocus.Domain.DTO.Request.Account;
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
        private readonly IAccountService _accountService;
        private readonly ICurrentUserService _currentUser;

        public AccountController(
            IAccountService accountService,
            ICurrentUserService currentUser)
        {
            _accountService = accountService;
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

        [HttpGet("profile")]
        public async Task<IActionResult> GetProfile(CancellationToken cancellationToken)
        {
            var response = await _accountService.GetProfileAsync(cancellationToken);

            return this.ToActionResult(response);
        }

        [HttpPut("profile/birth-date")]
        public async Task<IActionResult> UpdateBirthDate(
            [FromBody] UpdateBirthDateRequest request,
            CancellationToken cancellationToken)
        {
            var response = await _accountService.UpdateBirthDateAsync(
                request,
                cancellationToken
            );

            return this.ToActionResult(response);
        }

        [HttpPut("profile/interests")]
        public async Task<IActionResult> UpdateInterests(
            [FromBody] UpdateInterestsRequest request,
            CancellationToken cancellationToken)
        {
            var response = await _accountService.UpdateInterestsAsync(
                request,
                cancellationToken
            );

            return this.ToActionResult(response);
        }
    }
}