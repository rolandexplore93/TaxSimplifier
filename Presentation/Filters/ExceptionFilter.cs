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
            { typeof(UnauthorizedAccessException), HandleUnauthorizedAccessException }
            //{ typeof(ValidationException), HandleValidationException },
            //{ typeof(NotFoundException), HandleNotFoundException },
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
            exception.RequiredRoles);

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
