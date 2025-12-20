using Application.Commands.Auth;
using Application.Common.Logging;
using Application.Interfaces;
using Application.Queries.Auth;
using Application.Services.Identity;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Presentation.DTO.Auth;
using Presentation.DTO.Common;
using Presentation.Helpers;
using System.Security.Claims;

namespace Presentation.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IUserIpAccessor _userIpAccessor;
    private readonly ILoggerManager _loggerManager;
    private readonly bool _isDevelopment;

    public AuthController(
        IMediator mediator,
        IUserIpAccessor userIpAccessor,
        ILoggerManager loggerManager,
        Microsoft.Extensions.Hosting.IHostEnvironment env)
    {
        _mediator = mediator;
        _userIpAccessor = userIpAccessor;
        _loggerManager = loggerManager;
        _isDevelopment = env.IsDevelopment();
    }

    /// <summary>
    /// Register a new user account
    /// </summary>
    [HttpPost("register")]
    public async Task<ActionResult<BaseResponse<object>>> Register([FromBody] RegisterUserCommand command)
    {
        _loggerManager.LogInfo("Registration attempt for email: {Email}", command.Email);

        command.IpAddress = _userIpAccessor.GetUserIp();
        var result = await _mediator.Send(command);

        if (result.Success)
        {
            return Ok(new BaseResponse<object>(true, result.Message, null));
        }

        return BadRequest(new BaseResponse<object>(false, result.Message, null, result.Errors));
    }

    /// <summary>
    /// Login with email and password
    /// </summary>
    /// <remarks>
    /// SECURITY: Refresh token is set as HttpOnly cookie (not in response body)
    /// </remarks>
    [HttpPost("login")]
    public async Task<ActionResult<BaseResponse<LoginResultDto>>> Login([FromBody] LoginCommand command)
    {
        _loggerManager.LogInfo("Login attempt for email: {Email}", command.Email);

        var ipAddress = _userIpAccessor.GetUserIp();
        command.IpAddress = ipAddress;

        var result = await _mediator.Send(command);

        if (result.Success)
        {

            AuthCookieHelper.SetRefreshTokenCookie(
                Response,
                result.RefreshToken,
                DateTimeOffset.UtcNow.AddDays(7),
                _isDevelopment);

            var responseDto = new LoginResultDto
            {
                Success = true,
                UserId = result.UserId,
                FirstName = result.FirstName,
                LastName = result.LastName,
                Email = result.Email,
                FromPath = result.FromPath,
                Roles = result.Roles,
                AccessToken = result.AccessToken,
                AccessTokenExpiration = result.AccessTokenExpiration
            };

            return Ok(new BaseResponse<LoginResultDto>(true, "Login successful", responseDto));
        }

        if (result.RequiresTwoFactor)
        {
            return BadRequest(new BaseResponse<LoginResultDto>(false, "Two-factor authentication required", null, result.Errors));
        }

        if (result.IsLockedOut)
        {
            return BadRequest(new BaseResponse<LoginResultDto>(false, "Account locked. Please try again later.", null, result.Errors));
        }

        return Unauthorized(new BaseResponse<LoginResultDto>(
            false,
            "Login failed",
            null,
            result.Errors));
    }

    /// <summary>
    /// Refresh access token using refresh token from HttpOnly cookie
    /// </summary>
    /// <remarks>
    /// SECURITY: Reads refresh token from HttpOnly cookie (not from request body)
    /// </remarks>
    [HttpPost("refresh-token")]
    public async Task<ActionResult<BaseResponse<RefreshTokenResultDto>>> RefreshToken()
    {
        var ipAddress = _userIpAccessor.GetUserIp();
        var refreshToken = AuthCookieHelper.GetRefreshTokenFromCookie(Request);

        if (string.IsNullOrEmpty(refreshToken))
        {
            return Unauthorized(new BaseResponse<RefreshTokenResultDto>(
                false,
                "Refresh token not found. Please login again.",
                null));
        }

        var command = new RefreshTokenCommand
        {
            RefreshToken = refreshToken,
            IpAddress = ipAddress
        };

        var result = await _mediator.Send(command);

        if (result.Success)
        {

            AuthCookieHelper.SetRefreshTokenCookie(
                Response,
                result.RefreshToken,
                DateTimeOffset.UtcNow.AddDays(7),
                _isDevelopment);

            var responseDto = new RefreshTokenResultDto
            {
                AccessToken = result.AccessToken,
                AccessTokenExpiration = result.AccessTokenExpiration,
                Success = true
            };

            return Ok(new BaseResponse<RefreshTokenResultDto>(true, "Token refreshed successfully", responseDto));
        }

        return Unauthorized(new BaseResponse<RefreshTokenResultDto>(false, "Token refresh failed", null, result.Errors));
    }

    /// <summary>
    /// Logout and revoke refresh token
    /// </summary>
    /// <remarks>
    /// SECURITY: Reads refresh token from HttpOnly cookie and clears it
    /// </remarks>
    [Authorize]
    [HttpPost("logout")]
    public async Task<ActionResult<BaseResponse<object>>> Logout()
    {
        var ipAddress = _userIpAccessor.GetUserIp();
        var refreshToken = AuthCookieHelper.GetRefreshTokenFromCookie(Request);

        if (string.IsNullOrEmpty(refreshToken))
        {
            return BadRequest(new BaseResponse<object>(false, "No active session found", null));
        }

        var command = new LogoutCommand
        {
            RefreshToken = refreshToken,
            IpAddress = ipAddress
        };

        var result = await _mediator.Send(command);

        if (result)
        {
            AuthCookieHelper.ClearRefreshTokenCookie(Response);
            return Ok(new BaseResponse<object>(true, "Logged out successfully", null));
        }

        return BadRequest(new BaseResponse<object>(false, "Logout failed", null));
    }

    /// <summary>
    /// Request password reset email
    /// </summary>
    [HttpPost("forgot-password")]
    public async Task<ActionResult<BaseResponse<object>>> ForgotPassword([FromBody] ForgotPasswordCommand command)
    {
        var result = await _mediator.Send(command);

        if (result)
        {
            return Ok(new BaseResponse<object>(true, "We have sent a password reset link to your email. Thank you.", null));
        }

        return BadRequest(new BaseResponse<object>(false, "We are sorry, the requested action cannot be completed due to technical reasons. Please try again later or contact our support team..", null));
    }

    /// <summary>
    /// Reset password using reset token
    /// </summary>
    [HttpPost("reset-password")]
    public async Task<ActionResult<BaseResponse<ResetPasswordResult>>> ResetPassword([FromBody] ResetPasswordCommand command)
    {
        command.IpAddress = _userIpAccessor.GetUserIp();
        var result = await _mediator.Send(command);
        
        if (result.Success)
        {
            return Ok(new BaseResponse<ResetPasswordResult>(true, result.Message, result));
        }

        return BadRequest(new BaseResponse<ResetPasswordResult>(false, result.Message, null, result.Errors));
    }

    /// <summary>
    /// Change password for authenticated user
    /// </summary>
    [Authorize]
    [HttpPost("change-password")]
    public async Task<ActionResult<BaseResponse<ChangePasswordResult>>> ChangePassword([FromBody] ChangePasswordCommand command)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized(new BaseResponse<ChangePasswordResult>(false, "User not authenticated", null));
        }

        command.UserId = Guid.Parse(userId);
        var result = await _mediator.Send(command);

        if (result.Success)
        {
            return Ok(new BaseResponse<ChangePasswordResult>(true, result.Message, result));
        }

        return BadRequest(new BaseResponse<ChangePasswordResult>(false, result.Message, null, result.Errors));
    }

    /// <summary>
    /// Confirm email address
    /// </summary>
    /// <remarks>
    /// AUTO-LOGIN: After email confirmation, user is automatically logged in
    /// SECURITY: Refresh token is set as HttpOnly cookie
    /// </remarks>
    [HttpPost("confirm-email")]
    public async Task<ActionResult<BaseResponse<ConfirmEmailResultDto>>> ConfirmEmail([FromBody] ConfirmEmailCommand command)
    {
        command.IpAddress = _userIpAccessor.GetUserIp();
        var result = await _mediator.Send(command);

        if (result.Success)
        {

            AuthCookieHelper.SetRefreshTokenCookie(
                Response,
                result.RefreshToken,
                DateTimeOffset.UtcNow.AddDays(7),
                _isDevelopment);

            var responseDto = new ConfirmEmailResultDto
            {
                Success = true,
                UserId = result.UserId,
                FirstName = result.FirstName,
                LastName = result.LastName,
                Email = result.Email,
                FromPath = result.FromPath,
                Roles = result.Roles,
                AccessToken = result.AccessToken,
                AccessTokenExpiration = result.AccessTokenExpiration
            };

            return Ok(new BaseResponse<ConfirmEmailResultDto>(
                true,
                "Email confirmed successfully! Redirecting to your dashboard...",
                responseDto));
        }

        return BadRequest(new BaseResponse<ConfirmEmailResultDto>(
            false,
            "Email confirmation failed. The link may be invalid or expired.",
            null));
    }

    /// <summary>
    /// Resend email confirmation
    /// </summary>
    [HttpPost("resend-confirmation")]
    public async Task<ActionResult<BaseResponse<object>>> ResendConfirmation([FromBody] ResendEmailConfirmationCommand command)
    {
        await _mediator.Send(command);

        // Always return success for security
        return Ok(new BaseResponse<object>(true, "If the email exists and is not confirmed, a confirmation link has been sent.", null));
    }

    /// <summary>
    /// Verify if a token is valid
    /// </summary>
    [HttpPost("verify-token")]
    public async Task<ActionResult<BaseResponse<VerifyTokenResult>>> VerifyToken([FromBody] VerifyTokenQuery query)
    {
        var result = await _mediator.Send(query);

        return Ok(new BaseResponse<VerifyTokenResult>(
            result.IsValid,
            result.Message,
            result));
    }

    /// <summary>
    /// Get current authenticated user details
    /// </summary>
    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<BaseResponse<UserDetailsResult>>> GetCurrentUser()
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized(new BaseResponse<UserDetailsResult>(false, "User not authenticated", null));
        }

        var query = new GetCurrentUserQuery { UserId = Guid.Parse(userId) };
        var result = await _mediator.Send(query);

        if (result == null)
        {
            return NotFound(new BaseResponse<UserDetailsResult>(false, "User not found", null));
        }

        return Ok(new BaseResponse<UserDetailsResult>(true, "User details retrieved successfully", result));
    }

    /// <summary>
    /// Enable two-factor authentication - Step 1: Get QR code
    /// </summary>
    [Authorize]
    [HttpPost("2fa/enable")]
    public async Task<ActionResult<BaseResponse<Enable2FAResult>>> Enable2FA()
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized(new BaseResponse<Enable2FAResult>(false, "User not authenticated", null));
        }

        var command = new Enable2FACommand { UserId = Guid.Parse(userId) };
        var result = await _mediator.Send(command);

        if (result.Success)
        {
            return Ok(new BaseResponse<Enable2FAResult>(true, result.Message, result));
        }

        return BadRequest(new BaseResponse<Enable2FAResult>(false, result.Message, null));
    }

    /// <summary>
    /// Verify and complete two-factor authentication setup
    /// </summary>
    [Authorize]
    [HttpPost("2fa/verify")]
    public async Task<ActionResult<BaseResponse<object>>> Verify2FA([FromBody] Verify2FACommand command)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized(new BaseResponse<object>(false, "User not authenticated", null));
        }

        command.UserId = Guid.Parse(userId);
        var result = await _mediator.Send(command);

        if (result)
        {
            return Ok(new BaseResponse<object>(true, "Two-factor authentication enabled successfully", null));
        }

        return BadRequest(new BaseResponse<object>(false, "Invalid verification code", null));
    }

    /// <summary>
    /// Disable two-factor authentication
    /// </summary>
    [Authorize]
    [HttpPost("2fa/disable")]
    public async Task<ActionResult<BaseResponse<object>>> Disable2FA([FromBody] Disable2FACommand command)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized(new BaseResponse<object>(false, "User not authenticated", null));
        }

        command.UserId = Guid.Parse(userId);
        var result = await _mediator.Send(command);

        if (result)
        {
            return Ok(new BaseResponse<object>(true, "Two-factor authentication disabled successfully", null));
        }

        return BadRequest(new BaseResponse<object>(false, "Invalid verification code or 2FA not enabled", null));
    }
}
