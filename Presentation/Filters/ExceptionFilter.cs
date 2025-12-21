using Application.Exceptions;
using Authorization.Behaviors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Presentation.DTO.Common;

namespace Presentation.Filters;

public class ExceptionFilter : ExceptionFilterAttribute
{
    private readonly IHostEnvironment _hostEnvironment;
    private readonly ILogger<ExceptionFilter> _logger;
    private readonly IDictionary<Type, Action<ExceptionContext>> _exceptionHandlers;

    public ExceptionFilter(IHostEnvironment hostEnvironment, ILogger<ExceptionFilter> logger)
    {
        _hostEnvironment = hostEnvironment;
        _logger = logger;
        _exceptionHandlers = new Dictionary<Type, Action<ExceptionContext>>
        {
            { typeof(ForbiddenAccessException), HandleForbiddenAccessException },
            { typeof(UnauthorizedAccessException), HandleUnauthorizedAccessException },
            { typeof(FluentValidation.ValidationException), HandleFluentValidationException },
            { typeof(InvalidCredentialsException), HandleInvalidCredentialsException },
            { typeof(AccountLockedException), HandleAccountLockedException },
            { typeof(EmailNotConfirmedException), HandleEmailNotConfirmedException },
            { typeof(TwoFactorRequiredException), HandleTwoFactorRequiredException },
            { typeof(InvalidRefreshTokenException), HandleInvalidRefreshTokenException },
            { typeof(EmailConfirmationFailedException), HandleEmailConfirmationFailedException },
            { typeof(InvalidOperationException), HandleInvalidOperationException }
        };
    }

    public override void OnException(ExceptionContext context)
    {
        Type type = context.Exception.GetType();
        if (_exceptionHandlers.ContainsKey(type))
        {
            _exceptionHandlers[type].Invoke(context);
            return;
        }
        else if (context.Exception is BaseException)
        {
            HandleCustomException(context);
        }
        else
        {
            HandleUnknownException(context);
        }
        base.OnException(context);
    }

    private void HandleFluentValidationException(ExceptionContext context)
    {
        var exception = (FluentValidation.ValidationException)context.Exception;

        // Extract validation errors
        var errors = exception.Errors
            .Select(e => e.ErrorMessage)
            .ToList();

        _logger.LogWarning(
            "Validation failed: {Errors}",
            string.Join(", ", errors));

        var responseBody = new BaseResponse<object>(
            false,
            "One or more validation errors occurred.",
            null,
            errors);

        context.Result = new ObjectResult(responseBody)
        {
            StatusCode = Microsoft.AspNetCore.Http.StatusCodes.Status400BadRequest
        };
        context.ExceptionHandled = true;
    }

    private void HandleInvalidCredentialsException(ExceptionContext context)
    {
        var exception = (InvalidCredentialsException)context.Exception;

        _logger.LogWarning("Invalid login credentials attempt");

        var responseBody = new BaseResponse<object>(
            false,
            exception.Message,
            null);

        context.Result = new ObjectResult(responseBody)
        {
            StatusCode = Microsoft.AspNetCore.Http.StatusCodes.Status401Unauthorized
        };
        context.ExceptionHandled = true;
    }

    private void HandleAccountLockedException(ExceptionContext context)
    {
        var exception = (AccountLockedException)context.Exception;

        _logger.LogWarning("Login attempt on locked account");

        var responseBody = new BaseResponse<object>(
            false,
            exception.Message,
            null);

        context.Result = new ObjectResult(responseBody)
        {
            StatusCode = Microsoft.AspNetCore.Http.StatusCodes.Status403Forbidden
        };
        context.ExceptionHandled = true;
    }

    private void HandleEmailNotConfirmedException(ExceptionContext context)
    {
        var exception = (EmailNotConfirmedException)context.Exception;

        _logger.LogWarning("Login attempt with unconfirmed email");

        var responseBody = new BaseResponse<object>(
            false,
            exception.Message,
            null);

        context.Result = new ObjectResult(responseBody)
        {
            StatusCode = Microsoft.AspNetCore.Http.StatusCodes.Status403Forbidden
        };
        context.ExceptionHandled = true;
    }

    private void HandleTwoFactorRequiredException(ExceptionContext context)
    {
        var exception = (TwoFactorRequiredException)context.Exception;

        _logger.LogInformation("Two-factor authentication required for login");

        var responseBody = new BaseResponse<object>(
            false,
            exception.Message,
            null);

        context.Result = new ObjectResult(responseBody)
        {
            StatusCode = Microsoft.AspNetCore.Http.StatusCodes.Status401Unauthorized
        };
        context.ExceptionHandled = true;
    }

    private void HandleInvalidRefreshTokenException(ExceptionContext context)
    {
        var exception = (InvalidRefreshTokenException)context.Exception;

        _logger.LogWarning("Invalid refresh token attempt");

        var responseBody = new BaseResponse<object>(
            false,
            exception.Message,
            null);

        context.Result = new ObjectResult(responseBody)
        {
            StatusCode = Microsoft.AspNetCore.Http.StatusCodes.Status401Unauthorized
        };
        context.ExceptionHandled = true;
    }

    private void HandleEmailConfirmationFailedException(ExceptionContext context)
    {
        var exception = (EmailConfirmationFailedException)context.Exception;

        _logger.LogWarning("Email confirmation failed");

        var responseBody = new BaseResponse<object>(
            false,
            exception.Message,
            null);

        context.Result = new ObjectResult(responseBody)
        {
            StatusCode = Microsoft.AspNetCore.Http.StatusCodes.Status400BadRequest
        };
        context.ExceptionHandled = true;
    }

    private void HandleInvalidOperationException(ExceptionContext context)
    {
        var exception = (InvalidOperationException)context.Exception;

        _logger.LogWarning("Invalid operation: {Message}", exception.Message);

        var responseBody = new BaseResponse<object>(
            false,
            exception.Message,
            null);

        context.Result = new ObjectResult(responseBody)
        {
            StatusCode = Microsoft.AspNetCore.Http.StatusCodes.Status400BadRequest
        };
        context.ExceptionHandled = true;
    }

    private void HandleForbiddenAccessException(ExceptionContext context)
    {
        var exception = (ForbiddenAccessException)context.Exception;

        _logger.LogWarning(
            "Forbidden access attempt: {Message}. Required roles: {Roles}",
            exception.Message,
            string.Join(", ", exception.RequiredRoles));

        var responseBody = new BaseResponse<object>(
            false,
            exception.Message,
            null,
            null);

        context.Result = new ObjectResult(responseBody)
        {
            StatusCode = Microsoft.AspNetCore.Http.StatusCodes.Status403Forbidden
        };
        context.ExceptionHandled = true;
    }

    private void HandleUnauthorizedAccessException(ExceptionContext context)
    {
        _logger.LogWarning("Unauthorized access attempt: {Message}", context.Exception.Message);

        var responseBody = new BaseResponse<object>(
            false,
            "You must be authenticated to access this resource.",
            null);

        context.Result = new ObjectResult(responseBody)
        {
            StatusCode = Microsoft.AspNetCore.Http.StatusCodes.Status401Unauthorized
        };
        context.ExceptionHandled = true;
    }

    private void HandleUnknownException(ExceptionContext context)
    {
        if (_hostEnvironment.IsDevelopment() || _hostEnvironment.IsStaging())
        {
            _logger.LogError(context.Exception, null);
        }

        string message = $"Something went wrong, an unknown error occured, please try again later.";

        var responseBody = new BaseResponse<object>(false, message, null);
        context.Result = new ObjectResult(responseBody) { StatusCode = Microsoft.AspNetCore.Http.StatusCodes.Status500InternalServerError };
        context.ExceptionHandled = true;
    }

    private void HandleCustomException(ExceptionContext context)
    {
        BaseException exception = (BaseException)context.Exception;
        var responseBody = new BaseResponse<object>(false, exception.Message, null);
        context.Result = new ObjectResult(responseBody) { StatusCode = exception.Code };
        context.ExceptionHandled = true;
    }
}
