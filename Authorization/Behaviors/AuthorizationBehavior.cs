using Authorization.Attributes;
using Authorization.Models;
using Authorization.Requirements;
using Authorization.Services;
using MediatR;
using Microsoft.Extensions.Logging;
using System.Reflection;
using System.Security.Claims;

namespace Authorization.Behaviors;

/// <summary>
/// MediatR Pipeline Behavior that automatically checks authorization
/// for any command/query decorated with [Authorize] attribute
/// </summary>
public class AuthorizationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly IAuthorizationService _authorizationService;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILogger<AuthorizationBehavior<TRequest, TResponse>> _logger;

    public AuthorizationBehavior(
        IAuthorizationService authorizationService,
        ICurrentUserService currentUserService,
        ILogger<AuthorizationBehavior<TRequest, TResponse>> logger)
    {
        _authorizationService = authorizationService;
        _currentUserService = currentUserService;
        _logger = logger;
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        // Check if the request has [Authorize] attribute
        var authorizeAttribute = typeof(TRequest).GetCustomAttribute<AuthorizeAttribute>();

        if (authorizeAttribute == null)
        {
            // No authorization required, proceed
            return await next();
        }

        // Get current user context
        var userContext = await _currentUserService.GetCurrentUserContextAsync();

        if (userContext == null || !userContext.UserId.HasValue)
        {
            _logger.LogWarning("Authorization failed: No authenticated user for {RequestType}", typeof(TRequest).Name);
            throw new UnauthorizedAccessException("User is not authenticated");
        }

        // Build authorization context
        var authContext = new AuthorizationContext
        {
            UserId = userContext.UserId.Value,
            Roles = userContext.Roles.ToList(),
            IpAddress = userContext.IpAddress,
            ResourceId = GetResourceId(request),
            ResourceOwnerId = GetResourceOwnerId(request)
        };

        // Perform authorization check
        var authResult = await _authorizationService.AuthorizeAsync(
            authContext,
            authorizeAttribute.Method,
            authorizeAttribute.Resource,
            authorizeAttribute.AllowOwnerAccess);

        if (!authResult.Succeeded)
        {
            _logger.LogWarning(
                "Authorization failed for user {UserId} on {RequestType}: {Reason}. Required roles: {Roles}",
                userContext.UserId,
                typeof(TRequest).Name,
                authResult.FailureReason,
                string.Join(", ", authResult.RequiredRoles));

            throw new ForbiddenAccessException(
                authResult.FailureReason ?? "You do not have permission to perform this operation",
                authResult.RequiredRoles);
        }

        _logger.LogInformation(
            "Authorization succeeded for user {UserId} on {RequestType}",
            userContext.UserId,
            typeof(TRequest).Name);

        // Authorization passed, proceed with handler
        return await next();
    }

    /// <summary>
    /// Extract resource ID from the request (e.g., TaxProfileId, DocumentId)
    /// </summary>
    private string? GetResourceId(TRequest request)
    {
        try
        {
            // Look for common ID properties
            var idProperty = typeof(TRequest).GetProperty("Id")
                ?? typeof(TRequest).GetProperty("ResourceId")
                ?? typeof(TRequest).GetProperty("TaxProfileId")
                ?? typeof(TRequest).GetProperty("DocumentId");

            if (idProperty != null)
            {
                var value = idProperty.GetValue(request);
                return value?.ToString();
            }
        }
        catch
        {
            // Ignore errors
        }

        return null;
    }

    /// <summary>
    /// Try to extract resource owner ID from the request
    /// </summary>
    private Guid? GetResourceOwnerId(TRequest request)
    {
        try
        {
            // Look for owner ID properties
            var ownerProperty = typeof(TRequest).GetProperty("OwnerId")
                ?? typeof(TRequest).GetProperty("UserId")
                ?? typeof(TRequest).GetProperty("CreatedBy");

            if (ownerProperty != null)
            {
                var value = ownerProperty.GetValue(request);
                if (value is Guid guidValue)
                {
                    return guidValue;
                }
            }
        }
        catch
        {
            // Ignore errors
        }

        return null;
    }
}

/// <summary>
/// Exception thrown when user is forbidden from accessing a resource
/// </summary>
public class ForbiddenAccessException : Exception
{
    public List<string> RequiredRoles { get; }

    public ForbiddenAccessException(string message, List<string> requiredRoles) : base(message)
    {
        RequiredRoles = requiredRoles;
    }
}

/// <summary>
/// Service to get current authenticated user information
/// </summary>
public interface ICurrentUserService
{
    Task<UserContext?> GetCurrentUserContextAsync();
}

/// <summary>
/// Current user context
/// </summary>
public class UserContext
{
    public Guid? UserId { get; set; }
    public string? Email { get; set; }
    public List<string> Roles { get; set; } = new();
    public string? IpAddress { get; set; }
}
