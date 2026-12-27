using DayInFocusAPI.RateLimiting;
using DayInFocus.Domain.Enum;
using DayInFocus.Domain.DTO.Request.Auth;
using DayInFocus.Service.Auth.Attributes;
using DayInFocus.Service.Auth.Interfaces;
using DayInFocusAPI.Extensions;
using Microsoft.AspNetCore.Mvc;

namespace DayInFocusAPI.Controllers
{
    [Route("api/auth")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpPost("register")]
        [AuthRateLimit(AuthRequestKind.Registration)]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        {
            var response = await _authService.RegisterAsync(request);

            return this.ToActionResult(response);
        }

        [HttpPost("login")]
        [NewSession]
        [AuthRateLimit(AuthRequestKind.Login)]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            var response = await _authService.LoginAsync(request);

            return this.ToActionResult(response);
        }

        [HttpPost("confirm-email")]
        [NewSession]
        [AuthRateLimit(AuthRequestKind.Token)]
        public async Task<IActionResult> ConfirmEmail([FromBody] ConfirmEmailRequest request)
        {
            var response = await _authService.ConfirmEmailAsync(request);

            return this.ToActionResult(response);
        }

        [HttpPost("complete-onboarding")]
        [NewSession]
        [AuthRateLimit(AuthRequestKind.Token)]
        public async Task<IActionResult> CompleteOnboarding([FromBody] CompleteOnboardingRequest request)
        {
            var response = await _authService.CompleteOnboardingAsync(request);

            return this.ToActionResult(response);
        }

        [HttpPost("forgot-password")]
        [AuthRateLimit(AuthRequestKind.Email)]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request)
        {
            var response = await _authService.ForgotPasswordAsync(request);

            return this.ToActionResult(response);
        }

        [HttpPost("reset-password")]
        [AuthRateLimit(AuthRequestKind.Token)]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request)
        {
            var response = await _authService.ResetPasswordAsync(request);

            return this.ToActionResult(response);
        }

        [HttpPost("resend-confirmation")]
        [AuthRateLimit(AuthRequestKind.Email)]
        public async Task<IActionResult> ResendConfirmation([FromBody] ResendConfirmationRequest request)
        {
            var response = await _authService.ResendConfirmationAsync(request);

            return this.ToActionResult(response);
        }

        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            var response = await _authService.LogoutAsync();

            return this.ToActionResult(response);
        }
    }
}