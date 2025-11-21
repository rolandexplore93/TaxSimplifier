using Application.Exceptions;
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
            //{ typeof(ValidationException), HandleValidationException },
            //{ typeof(NotFoundException), HandleNotFoundException },
            //{ typeof(UnauthorizedAccessException), HandleUnauthorizedAccessException }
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
