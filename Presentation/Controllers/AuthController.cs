using Application.Commands.Auth;
using Application.Common.Logging;
using Application.Interfaces;
using Application.Queries.Auth;
using Application.Services.Identity;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Presentation.DTO.Common;
using System.Security.Claims;

namespace Presentation.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IUserIpAccessor _userIpAccessor;
    private readonly ILoggerManager _loggerManager;

    public AuthController(
        IMediator mediator,
        IUserIpAccessor userIpAccessor,
        ILoggerManager loggerManager)
    {
        _mediator = mediator;
        _userIpAccessor = userIpAccessor;
        _loggerManager = loggerManager;
    }

    /// <summary>
    /// Register a new user account
    /// </summary>
    [HttpPost("register")]
    public async Task<ActionResult<BaseResponse<RegisterUserResult>>> Register([FromBody] RegisterUserCommand command)
    {
        _loggerManager.LogInfo("Registration attempt for email: {Email}", command.Email);

        try
        {
            // Get IP address from middleware if not provided
            command.IpAddress = _userIpAccessor.GetUserIp();

            var result = await _mediator.Send(command);

            if (result.Success)
            {
                return Ok(new BaseResponse<RegisterUserResult>(
                    true,
                    "Registration successful! Please check your email to confirm your account.",
                    result));
            }

            return BadRequest(new BaseResponse<RegisterUserResult>(false, result.Message, null, result.Errors));
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Registration error for {Email}", ex, command.Email);
            return StatusCode(500, new BaseResponse<RegisterUserResult>(false, "An error occurred during registration. Please try again later.", null));
        }
    }

    /// <summary>
    /// Login with email and password
    /// </summary>
    [HttpPost("login")]
    public async Task<ActionResult<BaseResponse<LoginResult>>> Login([FromBody] LoginCommand command)
    {
        _loggerManager.LogInfo("Login attempt for email: {Email}", command.Email);

        try
        {
            var ipAddress = _userIpAccessor.GetUserIp();
            command.IpAddress = ipAddress;

            var result = await _mediator.Send(command);

            if (result.Success)
            {
                return Ok(new BaseResponse<LoginResult>(true, "Login successful", result));
            }

            if (result.RequiresTwoFactor)
            {
                return BadRequest(new BaseResponse<LoginResult>(false, "Two-factor authentication required", null, result.Errors));
            }

            if (result.IsLockedOut)
            {
                return BadRequest(new BaseResponse<LoginResult>(false, "Account locked. Please try again later.", null, result.Errors));
            }

            return Unauthorized(new BaseResponse<LoginResult>(
                false,
                "Login failed",
                null,
                result.Errors));
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Login error for {Email}", ex, command.Email);
            return StatusCode(500, new BaseResponse<LoginResult>(false, "An error occurred during login. Please try again later.", null));
        }
    }

    /// <summary>
    /// Refresh access token using refresh token
    /// </summary>
    [HttpPost("refresh-token")]
    public async Task<ActionResult<BaseResponse<RefreshTokenResult>>> RefreshToken([FromBody] RefreshTokenCommand command)
    {
        try
        {
            var ipAddress = _userIpAccessor.GetUserIp();
            command.IpAddress = ipAddress;

            var result = await _mediator.Send(command);

            if (result.Success)
            {
                return Ok(new BaseResponse<RefreshTokenResult>(true, "Token refreshed successfully", result));
            }

            return Unauthorized(new BaseResponse<RefreshTokenResult>(false, "Token refresh failed", null, result.Errors));
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Token refresh error", ex);
            return StatusCode(500, new BaseResponse<RefreshTokenResult>(false, "An error occurred during token refresh. Please try again later.", null));
        }
    }

    /// <summary>
    /// Logout and revoke refresh token
    /// </summary>
    [Authorize]
    [HttpPost("logout")]
    public async Task<ActionResult<BaseResponse<object>>> Logout([FromBody] LogoutCommand command)
    {
        try
        {
            var ipAddress = _userIpAccessor.GetUserIp();
            command.IpAddress = ipAddress;

            var result = await _mediator.Send(command);

            if (result)
            {
                return Ok(new BaseResponse<object>(true, "Logged out successfully", null));
            }

            return BadRequest(new BaseResponse<object>(false, "Logout failed", null));
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Logout error", ex);
            return StatusCode(500, new BaseResponse<object>(false, "An error occurred during logout. Please try again later.", null));
        }
    }

    /// <summary>
    /// Request password reset email
    /// </summary>
    [HttpPost("forgot-password")]
    public async Task<ActionResult<BaseResponse<object>>> ForgotPassword([FromBody] ForgotPasswordCommand command)
    {
        try
        {
            var result = await _mediator.Send(command);

            // Always return success for security (don't reveal if email exists)
            return Ok(new BaseResponse<object>(true, "If the email exists, a password reset link has been sent.", null));
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Forgot password error for {Email}", ex, command.Email);
            return StatusCode(500, new BaseResponse<object>(false, "An error occurred. Please try again later.", null));
        }
    }

    /// <summary>
    /// Reset password using reset token
    /// </summary>
    [HttpPost("reset-password")]
    public async Task<ActionResult<BaseResponse<ResetPasswordResult>>> ResetPassword([FromBody] ResetPasswordCommand command)
    {
        try
        {
            var result = await _mediator.Send(command);

            if (result.Success)
            {
                return Ok(new BaseResponse<ResetPasswordResult>(true, result.Message, result));
            }

            return BadRequest(new BaseResponse<ResetPasswordResult>(false, result.Message, null, result.Errors));
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Reset password error for {Email}", ex, command.Email);
            return StatusCode(500, new BaseResponse<ResetPasswordResult>(false, "An error occurred. Please try again later.", null));
        }
    }

    /// <summary>
    /// Change password for authenticated user
    /// </summary>
    [Authorize]
    [HttpPost("change-password")]
    public async Task<ActionResult<BaseResponse<ChangePasswordResult>>> ChangePassword([FromBody] ChangePasswordCommand command)
    {
        try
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
        catch (Exception ex)
        {
            _loggerManager.LogError("Change password error", ex);
            return StatusCode(500, new BaseResponse<ChangePasswordResult>(false, "An error occurred. Please try again later.", null));
        }
    }

    /// <summary>
    /// Confirm email address
    /// </summary>
    [HttpPost("confirm-email")]
    public async Task<ActionResult<BaseResponse<ConfirmEmailResult>>> ConfirmEmail([FromBody] ConfirmEmailCommand command)
    {
        try
        {
            var result = await _mediator.Send(command);

            if (result.Success)
            {
                return Ok(new BaseResponse<ConfirmEmailResult>(
                    true,
                    "Email confirmed successfully! Redirecting to your dashboard...",
                    result));
            }

            return BadRequest(new BaseResponse<ConfirmEmailResult>(
                false,
                "Email confirmation failed. The link may be invalid or expired.",
                null));
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Confirm email error", ex);
            return StatusCode(500, new BaseResponse<ConfirmEmailResult>(
                false,
                    "An error occurred. Please try again later.",
                null));
        }
    }

    /// <summary>
    /// Resend email confirmation
    /// </summary>
    [HttpPost("resend-confirmation")]
    public async Task<ActionResult<BaseResponse<object>>> ResendConfirmation([FromBody] ResendEmailConfirmationCommand command)
    {
        try
        {
            var result = await _mediator.Send(command);

            // Always return success for security
            return Ok(new BaseResponse<object>(true, "If the email exists and is not confirmed, a confirmation link has been sent.", null));
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Resend confirmation error for {Email}", ex, command.Email);
            return StatusCode(500, new BaseResponse<object>(false, "An error occurred. Please try again later.", null));
        }
    }

    /// <summary>
    /// Verify if a token is valid
    /// </summary>
    [HttpPost("verify-token")]
    public async Task<ActionResult<BaseResponse<VerifyTokenResult>>> VerifyToken([FromBody] VerifyTokenQuery query)
    {
        try
        {
            var result = await _mediator.Send(query);

            return Ok(new BaseResponse<VerifyTokenResult>(
                result.IsValid,
                result.Message,
                result));
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Verify token error", ex);
            return StatusCode(500, new BaseResponse<VerifyTokenResult>(false, "An error occurred. Please try again later.", null));
        }
    }

    /// <summary>
    /// Get current authenticated user details
    /// </summary>
    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<BaseResponse<UserDetailsResult>>> GetCurrentUser()
    {
        try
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
        catch (Exception ex)
        {
            _loggerManager.LogError("Get current user error", ex);
            return StatusCode(500, new BaseResponse<UserDetailsResult>(false, "An error occurred. Please try again later.", null));
        }
    }

    /// <summary>
    /// Enable two-factor authentication - Step 1: Get QR code
    /// </summary>
    [Authorize]
    [HttpPost("2fa/enable")]
    public async Task<ActionResult<BaseResponse<Enable2FAResult>>> Enable2FA()
    {
        try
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
        catch (Exception ex)
        {
            _loggerManager.LogError("Enable 2FA error", ex);
            return StatusCode(500, new BaseResponse<Enable2FAResult>(false, "An error occurred. Please try again later.", null));
        }
    }

    /// <summary>
    /// Verify and complete two-factor authentication setup
    /// </summary>
    [Authorize]
    [HttpPost("2fa/verify")]
    public async Task<ActionResult<BaseResponse<object>>> Verify2FA([FromBody] Verify2FACommand command)
    {
        try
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
        catch (Exception ex)
        {
            _loggerManager.LogError("Verify 2FA error", ex);
            return StatusCode(500, new BaseResponse<object>(false, "An error occurred. Please try again later.", null));
        }
    }

    /// <summary>
    /// Disable two-factor authentication
    /// </summary>
    [Authorize]
    [HttpPost("2fa/disable")]
    public async Task<ActionResult<BaseResponse<object>>> Disable2FA([FromBody] Disable2FACommand command)
    {
        try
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
        catch (Exception ex)
        {
            _loggerManager.LogError("Disable 2FA error", ex);
            return StatusCode(500, new BaseResponse<object>(false, "An error occurred. Please try again later.", null));
        }
    }
}
