using Application.Commands.Auth;
using Application.Common.Logging;
using Application.DTOs.Dashboard;
using Application.DTOs.User;
using Application.Queries.Auth;
using Application.Queries.Dashboard;
using Application.Services.Identity;
using Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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

        command.IpAddress = _userIpAccessor.GetUserIp() ?? "unknown";
        await _mediator.Send(command);

        return Ok(new BaseResponse<object>(true, "Account creation is successful. Please check your email to confirm your account.", null));
    }

    [HttpPost("login")]
    public async Task<ActionResult<BaseResponse<UserDtoMinimal>>> Login([FromBody] LoginCommand command)
    {
        _loggerManager.LogInfo("Login attempt for email: {Email}", command.Email);

        var ipAddress = _userIpAccessor.GetUserIp() ?? "unknown";
        command.IpAddress = ipAddress;

        var result = await _mediator.Send(command);

        AuthCookieHelper.SetRefreshTokenCookie(
            Response,
            result.RefreshToken,
            result.RefreshTokenExpiration,
            _isDevelopment);

        var userDtoMinimal = new UserDtoMinimal
        {
            AccessToken = result.AccessToken,
            AccessTokenExpiration = result.AccessTokenExpiration
        };

        return Ok(new BaseResponse<UserDtoMinimal>(true, "Login successful", userDtoMinimal));
    }

    /// <summary>
    /// Refresh access token using refresh token
    /// </summary>
    [HttpPost("refresh-token")]
    public async Task<ActionResult<BaseResponse<UserDtoMinimal>>> RefreshToken()
    {
        var ipAddress = _userIpAccessor.GetUserIp() ?? "unknown";
        var refreshToken = AuthCookieHelper.GetRefreshTokenFromCookie(Request);

        if (string.IsNullOrEmpty(refreshToken))
        {
            return Unauthorized(new BaseResponse<RefreshTokenResult>(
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

        AuthCookieHelper.SetRefreshTokenCookie(
            Response,
            result.RefreshToken,
            result.RefreshTokenExpiration,
            _isDevelopment);

        var userDtoMinimal = new UserDtoMinimal
        {
            AccessToken = result.AccessToken,
            AccessTokenExpiration = result.AccessTokenExpiration
        };

        return Ok(new BaseResponse<UserDtoMinimal>(
            true,
            "Token refreshed successfully",
            userDtoMinimal));
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<ActionResult<BaseResponse<object>>> Logout()
    {
        var ipAddress = _userIpAccessor.GetUserIp() ?? "unknown";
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
        command.IpAddress = _userIpAccessor.GetUserIp() ?? "unknown";
        var result = await _mediator.Send(command);

        if (result)
        {
            return Ok(new BaseResponse<object>(true, "We have sent a password reset link to your email.", null));
        }

        return BadRequest(new BaseResponse<object>(false, "We are sorry, the requested action cannot be completed at this time. Please contact our support team for assistance.", null));
    }

    [HttpPost("reset-password")]
    public async Task<ActionResult<BaseResponse<object>>> ResetPassword([FromBody] ResetPasswordCommand command)
    {
        command.IpAddress = _userIpAccessor.GetUserIp() ?? "unknown";
        await _mediator.Send(command);
        return Ok(new BaseResponse<object>(true, "Password reset successful. You can now login with your new password.", null));
    }

    [Authorize]
    [HttpPost("change-password")]
    public async Task<ActionResult<BaseResponse<object>>> ChangePassword([FromBody] ChangePasswordCommand command)
    {
        command.IpAddress = _userIpAccessor.GetUserIp() ?? "unknown";
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized(new BaseResponse<object>(false, "Please login to perform this action", null));
        }

        command.UserId = Guid.Parse(userId);
        await _mediator.Send(command);
        return Ok(new BaseResponse<object>(true, "Password changed successfully", null));
    }

    [HttpPost("confirm-email")]
    public async Task<ActionResult<BaseResponse<UserDtoMinimal>>> ConfirmEmail([FromBody] ConfirmEmailCommand command)
    {
        command.IpAddress = _userIpAccessor.GetUserIp() ?? "unknown";
        var result = await _mediator.Send(command);


        AuthCookieHelper.SetRefreshTokenCookie(
            Response,
            result.RefreshToken,
            result.RefreshTokenExpiration,
            _isDevelopment);

        var userDtoMinimal = new UserDtoMinimal
        {
            AccessToken = result.AccessToken,
            AccessTokenExpiration = result.AccessTokenExpiration
        };

        return Ok(new BaseResponse<UserDtoMinimal>(
            true,
            "Email confirmed successfully! Redirecting to your dashboard...",
            userDtoMinimal));
    }

    [HttpPost("resend-confirmation")]
    public async Task<ActionResult<BaseResponse<object>>> ResendConfirmation([FromBody] ResendEmailConfirmationCommand command)
    {
        command.IpAddress = _userIpAccessor.GetUserIp() ?? "unknown";
        await _mediator.Send(command);

        return Ok(new BaseResponse<object>(true, "We have sent a new confirmation link to your email address.", null));
    }

    [HttpPost("verify-token")]
    public async Task<ActionResult<BaseResponse<VerifyTokenResult>>> VerifyToken([FromBody] VerifyTokenQuery query)
    {
        var result = await _mediator.Send(query);

        string message = result.IsValid
            ? (result.ExpiresAt.HasValue && result.ExpiresAt.Value < DateTime.UtcNow ? "Token has expired" : "Token is valid")
            : "Invalid token";

        return Ok(new BaseResponse<VerifyTokenResult>(
            result.IsValid,
            message,
            result));
    }

    /// <summary>
    /// Enable two-factor authentication (Get QR code)
    /// </summary>
    [Authorize]
    [HttpPost("2fa/enable")]
    public async Task<ActionResult<BaseResponse<Enable2FAResult>>> Enable2FA()
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized(new BaseResponse<Enable2FAResult>(false, "Please login to perform this action", null));
        }

        var command = new Enable2FACommand { UserId = Guid.Parse(userId) };
        command.IpAddress = _userIpAccessor.GetUserIp() ?? "unknown";
        var result = await _mediator.Send(command);

        string message = result.RequiresVerification
            ? "Scan the QR code with your authenticator app and enter the code to verify"
            : "Two-factor authentication enabled successfully";

        return Ok(new BaseResponse<Enable2FAResult>(true, message, result));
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
            return Unauthorized(new BaseResponse<object>(false, "Please login to perform this action", null));
        }

        command.UserId = Guid.Parse(userId);
        command.IpAddress = _userIpAccessor.GetUserIp() ?? "unknown";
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
            return Unauthorized(new BaseResponse<object>(false, "Please login to perform this action", null));
        }

        command.UserId = Guid.Parse(userId);
        command.IpAddress = _userIpAccessor.GetUserIp() ?? "unknown";
        var result = await _mediator.Send(command);

        if (result)
        {
            return Ok(new BaseResponse<object>(true, "Two-factor authentication disabled successfully", null));
        }

        return BadRequest(new BaseResponse<object>(false, "Invalid verification code or 2FA not enabled", null));
    }

    /// <summary>
    /// Get current authenticated user details
    /// </summary>
    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<BaseResponse<UserDto>>> GetCurrentUser()
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized(new BaseResponse<UserDto>(false, "Please login to perform this action", null));
        }

        var query = new GetCurrentUserQuery { UserId = Guid.Parse(userId) };
        var result = await _mediator.Send(query);

        if (result == null)
        {
            return NotFound(new BaseResponse<UserDto>(false, "User not found", null));
        }

        return Ok(new BaseResponse<UserDto>(true, "User details retrieved successfully", result));
    }

    /// <summary>
    /// Get dashboard data based on user's role
    /// </summary>
    /// <remarks>
    /// Returns role-specific dashboard data:
    /// - TaxPayer: Summary of their own tax filings
    /// - TaxExpert: Summary of filings assigned to them
    /// - TaxExpertLead: Personal assignments, overall filing requests, and team performance metrics
    /// </remarks>
    [Authorize]
    [HttpGet("dashboard")]
    [ProducesResponseType(typeof(BaseResponse<TaxPayerDashboardResult>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BaseResponse<TaxExpertDashboardResult>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BaseResponse<TaxExpertLeadDashboardResult>), StatusCodes.Status200OK)]
    public async Task<ActionResult<BaseResponse<object>>> GetDashboard()
    {
        var roles = User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();

        // Priority: TaxExpertLead > TaxExpert > TaxPayer
        // If user has multiple roles, return dashboard for highest priority role
        if (roles.Contains(UserRole.TaxExpertLead.ToString()))
        {
            var result = await _mediator.Send(new GetTaxExpertLeadDashboardQuery());
            return Ok(new BaseResponse<TaxExpertLeadDashboardResult>(true, "Dashboard retrieved successfully", result));
        }

        if (roles.Contains(UserRole.TaxExpert.ToString()))
        {
            var result = await _mediator.Send(new GetTaxExpertDashboardQuery());
            return Ok(new BaseResponse<TaxExpertDashboardResult>(true, "Dashboard retrieved successfully", result));
        }

        if (roles.Contains(UserRole.TaxPayer.ToString()))
        {
            var result = await _mediator.Send(new GetTaxPayerDashboardQuery());
            return Ok(new BaseResponse<TaxPayerDashboardResult>(true, "Dashboard retrieved successfully", result));
        }

        // For other roles (Admin, Support, Developer, Sales), return a generic message
        return Ok(new BaseResponse<object>(true, "Dashboard not available for your role", new { DashboardType = "Unsupported" }));
    }
}
