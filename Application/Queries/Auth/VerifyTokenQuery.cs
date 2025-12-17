using Application.Common.Logging;
using Application.Interfaces;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;

namespace Application.Queries.Auth;

/// <summary>
/// Query to verify if a token is valid
/// This class now serves as BOTH the DTO and Query
/// </summary>
public class VerifyTokenQuery : IRequest<VerifyTokenResult>
{
    [Required]
    public string Token { get; set; }
}

public class VerifyTokenResult
{
    public bool IsValid { get; set; }
    public Guid? UserId { get; set; }
    public string? Email { get; set; }
    public IEnumerable<string> Roles { get; set; } = new List<string>();
    public DateTime? ExpiresAt { get; set; }
    public string Message { get; set; }
}

public class VerifyTokenQueryValidator : AbstractValidator<VerifyTokenQuery>
{
    public VerifyTokenQueryValidator()
    {
        RuleFor(x => x.Token)
            .NotEmpty();
    }
}

public class VerifyTokenQueryHandler : IRequestHandler<VerifyTokenQuery, VerifyTokenResult>
{
    private readonly ITokenService _tokenService;
    private readonly ILoggerManager _loggerManager;

    public VerifyTokenQueryHandler(ITokenService tokenService, ILoggerManager loggerManager)
    {
        _tokenService = tokenService;
        _loggerManager = loggerManager;
    }

    public async Task<VerifyTokenResult> Handle(VerifyTokenQuery request, CancellationToken cancellationToken)
    {
        try
        {
            var principal = _tokenService.GetPrincipalFromExpiredToken(request.Token);

            if (principal == null)
            {
                return new VerifyTokenResult
                {
                    IsValid = false,
                    Message = "Invalid token"
                };
            }

            var userIdClaim = principal.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
            var emailClaim = principal.FindFirst(System.Security.Claims.ClaimTypes.Email);
            var roleClaims = principal.FindAll(System.Security.Claims.ClaimTypes.Role);

            var handler = new JwtSecurityTokenHandler();
            var jwtToken = handler.ReadJwtToken(request.Token);

            var isExpired = jwtToken.ValidTo < DateTime.UtcNow;

            return new VerifyTokenResult
            {
                IsValid = !isExpired,
                UserId = userIdClaim != null ? Guid.Parse(userIdClaim.Value) : null,
                Email = emailClaim?.Value,
                Roles = roleClaims.Select(c => c.Value),
                ExpiresAt = jwtToken.ValidTo,
                Message = isExpired ? "Token has expired" : "Token is valid"
            };
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Error during token verification", ex);
            return new VerifyTokenResult
            {
                IsValid = false,
                Message = "Token verification failed"
            };
        }
    }
}
