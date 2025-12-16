using Application.Commands.Auth;
using Application.Common.Logging;
using Application.Queries.Auth;
using Application.Services.Identity;
using AutoMapper;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Presentation.DTO.Auth;
using Presentation.DTO.Common;
using Presentation.DTO.User;
using System.Security.Claims;

namespace Presentation.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IMapper _mapper;
    private readonly IUserIpAccessor _userIpAccessor;
    private readonly ILoggerManager _loggerManager;

    public AuthController(
        IMediator mediator,
        IMapper mapper,
        IUserIpAccessor userIpAccessor,
        ILoggerManager loggerManager)
    {
        _mediator = mediator;
        _mapper = mapper;
        _userIpAccessor = userIpAccessor;
        _loggerManager = loggerManager;
    }

    /// <summary>
    /// Register a new user account
    /// </summary>
    [HttpPost("register")]
    public async Task<ActionResult<BaseResponse<object>>> Register([FromBody] RegisterRequest request)
    {
        _loggerManager.LogInfo("Registration attempt for email: {Email}", request.Email);

        try
        {
            var command = _mapper.Map<RegisterUserCommand>(request);
            
            // Get IP address from middleware if not provided
            command.IpAddress = _userIpAccessor.GetUserIp();

            var result = await _mediator.Send(command);

            if (result.Success)
            {
                var response = new RegisterResponse
                {
                    Message = "Registration successful! Please check your email to confirm your account."
                };

                return Ok(new BaseResponse<RegisterResponse>(true, response.Message, null));
            }

            return BadRequest(new BaseResponse<RegisterResponse>(false, result.Message, null, result.Errors));
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Registration error for {Email}", ex, request.Email);
            return StatusCode(500, new BaseResponse<RegisterResponse>(false, "An error occurred during registration. Please try again later.", null));
        }
    }

    /// <summary>
    /// Login with email and password
    /// </summary>
    [HttpPost("login")]
    public async Task<ActionResult<BaseResponse<LoginResponse>>> Login([FromBody] LoginRequest request)
    {
        _loggerManager.LogInfo("Login attempt for email: {Email}", request.Email);

        try
        {
            var ipAddress = _userIpAccessor.GetUserIp();
            var command = _mapper.Map<LoginCommand>(request);
            command.IpAddress = ipAddress;

            //var command = new LoginCommand
            //{
            //    Email = request.Email,
            //    Password = request.Password,
            //    IpAddress = ipAddress
            //};

            var result = await _mediator.Send(command);

            if (result.Success)
            {
                var loginResponse = new LoginResponse
                {
                    AccessToken = result.AccessToken,
                    RefreshToken = result.RefreshToken,
                    AccessTokenExpiration = result.AccessTokenExpiration,
                    RefreshTokenExpiration = result.RefreshTokenExpiration,
                    User = new UserResponse
                    {
                        Id = result.UserId,
                        Email = result.Email,
                        FirstName = result.FirstName,
                        LastName = result.LastName,
                        EmailConfirmed = true,
                        Roles = result.Roles
                    }
                };

                return Ok(new BaseResponse<LoginResponse>(true, "Login successful", loginResponse));
            }

            if (result.RequiresTwoFactor)
            {
                return BadRequest(new BaseResponse<LoginResponse>(false, "Two-factor authentication required", null, result.Errors));
            }

            if (result.IsLockedOut)
            {
                return BadRequest(new BaseResponse<LoginResponse>(false, "Account locked. Please try again later.", null, result.Errors));
            }

            return Unauthorized(new BaseResponse<LoginResponse>(
          false,
              "Login failed",
        null,
       result.Errors));
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Login error for {Email}", ex, request.Email);
            return StatusCode(500, new BaseResponse<LoginResponse>(false, "An error occurred during login. Please try again later.", null));
        }
    }

    /// <summary>
    /// Refresh access token using refresh token
    /// </summary>
    [HttpPost("refresh-token")]
    public async Task<ActionResult<BaseResponse<LoginResponse>>> RefreshToken([FromBody] RefreshTokenRequest request)
    {
        try
        {
            var ipAddress = _userIpAccessor.GetUserIp();
            var command = new RefreshTokenCommand
            {
                RefreshToken = request.RefreshToken,
                IpAddress = ipAddress
            };

            var result = await _mediator.Send(command);

            if (result.Success)
            {
                var response = new LoginResponse
                {
                    AccessToken = result.AccessToken,
                    RefreshToken = result.RefreshToken,
                    AccessTokenExpiration = result.AccessTokenExpiration,
                    RefreshTokenExpiration = result.RefreshTokenExpiration
                };

                return Ok(new BaseResponse<LoginResponse>(true, "Token refreshed successfully", response));
            }

            return Unauthorized(new BaseResponse<LoginResponse>(false, "Token refresh failed", null, result.Errors));
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Token refresh error", ex);
            return StatusCode(500, new BaseResponse<LoginResponse>(false, "An error occurred during token refresh. Please try again later.", null));
        }
    }

    /// <summary>
    /// Logout and revoke refresh token
    /// </summary>
    [Authorize]
    [HttpPost("logout")]
    public async Task<ActionResult<BaseResponse<object>>> Logout([FromBody] RefreshTokenRequest request)
    {
        try
        {
            var ipAddress = _userIpAccessor.GetUserIp();
            var command = new LogoutCommand
            {
                RefreshToken = request.RefreshToken,
                IpAddress = ipAddress
            };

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
    public async Task<ActionResult<BaseResponse<object>>> ForgotPassword([FromBody] ForgotPasswordRequest request)
    {
        try
        {
            var command = new ForgotPasswordCommand { Email = request.Email };
            var result = await _mediator.Send(command);

            // Always return success for security (don't reveal if email exists)
            return Ok(new BaseResponse<object>(true, "If the email exists, a password reset link has been sent.", null));
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Forgot password error for {Email}", ex, request.Email);
            return StatusCode(500, new BaseResponse<object>(false, "An error occurred. Please try again later.", null));
        }
    }

    /// <summary>
    /// Reset password using reset token
    /// </summary>
    [HttpPost("reset-password")]
    public async Task<ActionResult<BaseResponse<object>>> ResetPassword([FromBody] ResetPasswordRequest request)
    {
        try
        {
            var command = new ResetPasswordCommand
            {
                Email = request.Email,
                Token = request.Token,
                NewPassword = request.NewPassword,
                ConfirmPassword = request.ConfirmPassword
            };

            var result = await _mediator.Send(command);

            if (result.Success)
            {
                return Ok(new BaseResponse<object>(true, result.Message, null));
            }

            return BadRequest(new BaseResponse<object>(false, result.Message, null, result.Errors));
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Reset password error for {Email}", ex, request.Email);
            return StatusCode(500, new BaseResponse<object>(false, "An error occurred. Please try again later.", null));
        }
    }

    /// <summary>
    /// Change password for authenticated user
    /// </summary>
    [Authorize]
    [HttpPost("change-password")]
    public async Task<ActionResult<BaseResponse<object>>> ChangePassword([FromBody] ChangePasswordRequest request)
    {
        try
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized(new BaseResponse<object>(false, "User not authenticated", null));
            }

            var command = new ChangePasswordCommand
            {
                UserId = Guid.Parse(userId),
                CurrentPassword = request.CurrentPassword,
                NewPassword = request.NewPassword,
                ConfirmNewPassword = request.ConfirmNewPassword
            };

            var result = await _mediator.Send(command);

            if (result.Success)
            {
                return Ok(new BaseResponse<object>(true, result.Message, null));
            }

            return BadRequest(new BaseResponse<object>(false, result.Message, null, result.Errors));
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Change password error", ex);
            return StatusCode(500, new BaseResponse<object>(false, "An error occurred. Please try again later.", null));
        }
    }

    /// <summary>
    /// Confirm email address
    /// </summary>
    [HttpPost("confirm-email")]
    public async Task<ActionResult<BaseResponse<ConfirmEmailResponse>>> ConfirmEmail([FromBody] ConfirmEmailRequest request)
    {
        try
        {
            var command = _mapper.Map<ConfirmEmailCommand>(request);

            var result = await _mediator.Send(command);

            if (result.Success)
            {
                var response = new ConfirmEmailResponse
                {
                    FirstName = result.FirstName,
                    LastName = result.LastName,
                    Email = result.Email,
                    FromPath = result.FromPath,
                    Roles = result.Roles
                };

                return Ok(new BaseResponse<ConfirmEmailResponse>(
                    true,
                    "Email confirmed successfully! Redirecting to your dashboard...",
                    response));
            }

            return BadRequest(new BaseResponse<ConfirmEmailResponse>(
                false,
                "Email confirmation failed. The link may be invalid or expired.",
                null));
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Confirm email error", ex);
            return StatusCode(500, new BaseResponse<ConfirmEmailResponse>(
                false,
                "An error occurred. Please try again later.",
                null));
        }
    }

    /// <summary>
    /// Resend email confirmation
    /// </summary>
    [HttpPost("resend-confirmation")]
    public async Task<ActionResult<BaseResponse<object>>> ResendConfirmation([FromBody] ForgotPasswordRequest request)
    {
        try
        {
            var command = new ResendEmailConfirmationCommand { Email = request.Email };
            var result = await _mediator.Send(command);

            // Always return success for security
            return Ok(new BaseResponse<object>(true, "If the email exists and is not confirmed, a confirmation link has been sent.", null));
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Resend confirmation error for {Email}", ex, request.Email);
            return StatusCode(500, new BaseResponse<object>(false, "An error occurred. Please try again later.", null));
        }
    }

    /// <summary>
    /// Verify if a token is valid
    /// </summary>
    [HttpPost("verify-token")]
    public async Task<ActionResult<BaseResponse<VerifyTokenResult>>> VerifyToken([FromBody] RefreshTokenRequest request)
    {
        try
        {
            var query = new VerifyTokenQuery { Token = request.RefreshToken };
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
    public async Task<ActionResult<BaseResponse<UserResponse>>> GetCurrentUser()
    {
        try
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized(new BaseResponse<UserResponse>(false, "User not authenticated", null));
            }

            var query = new GetCurrentUserQuery { UserId = Guid.Parse(userId) };
            var result = await _mediator.Send(query);

            if (result == null)
            {
                return NotFound(new BaseResponse<UserResponse>(false, "User not found", null));
            }

            var userResponse = new UserResponse
            {
                Id = result.Id,
                Email = result.Email,
                FirstName = result.FirstName,
                LastName = result.LastName,
                PhoneNumber = result.PhoneNumber,
                EmailConfirmed = result.EmailConfirmed,
                PhoneNumberConfirmed = result.PhoneNumberConfirmed,
                TwoFactorEnabled = result.TwoFactorEnabled,
                Roles = result.Roles,
                CreatedAt = result.CreatedAt
            };

            return Ok(new BaseResponse<UserResponse>(true, "User details retrieved successfully", userResponse));
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Get current user error", ex);
            return StatusCode(500, new BaseResponse<UserResponse>(false, "An error occurred. Please try again later.", null));
        }
    }

    /// <summary>
    /// Enable two-factor authentication - Step 1: Get QR code
    /// </summary>
    [Authorize]
    [HttpPost("2fa/enable")]
    public async Task<ActionResult<BaseResponse<Enable2FAResponse>>> Enable2FA()
    {
        try
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized(new BaseResponse<Enable2FAResponse>(false, "User not authenticated", null));
            }

            var command = new Enable2FACommand { UserId = Guid.Parse(userId) };
            var result = await _mediator.Send(command);

            if (result.Success)
            {
                var response = new Enable2FAResponse
                {
                    Secret = result.Secret,
                    QrCodeUri = result.QrCodeUri,
                    QrCodeImage = result.QrCodeImage,
                    Message = result.Message
                };
                return Ok(new BaseResponse<Enable2FAResponse>(true, result.Message, response));
            }

            return BadRequest(new BaseResponse<Enable2FAResponse>(false, result.Message, null));
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Enable 2FA error", ex);
            return StatusCode(500, new BaseResponse<Enable2FAResponse>(false, "An error occurred. Please try again later.", null));
        }
    }

    /// <summary>
    /// Verify and complete two-factor authentication setup
    /// </summary>
    [Authorize]
    [HttpPost("2fa/verify")]
    public async Task<ActionResult<BaseResponse<object>>> Verify2FA([FromBody] Verify2FARequest request)
    {
        try
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized(new BaseResponse<object>(false, "User not authenticated", null));
            }

            // Note: In production, you should store the secret temporarily during setup
            // For now, we'll require the user to provide it or get it from session/cache
            var command = new Verify2FACommand
            {
                UserId = Guid.Parse(userId),
                Code = request.Code,
                Secret = request.Code // This should come from session/temp storage
            };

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
    public async Task<ActionResult<BaseResponse<object>>> Disable2FA([FromBody] Disable2FARequest request)
    {
        try
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized(new BaseResponse<object>(false, "User not authenticated", null));
            }

            var command = new Disable2FACommand
            {
                UserId = Guid.Parse(userId),
                Code = request.Code
            };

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
