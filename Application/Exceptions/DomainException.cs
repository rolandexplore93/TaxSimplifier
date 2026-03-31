namespace Application.Exceptions;

public class DomainException : Exception
{
    public string UserMessage { get; }
    public string LogMessage { get; }
    public ErrorCodes ErrorCode { get; }
    public int StatusCode { get; }

    public DomainException(
        string userMessage,
        string? logMessage = null,
        ErrorCodes errorCode = ErrorCodes.OperationFailed,
        int statusCode = StatusCodes.BadRequest)
        : base(userMessage)
    {
        UserMessage = userMessage;
        LogMessage = logMessage ?? userMessage;
        ErrorCode = errorCode;
        StatusCode = statusCode;
    }
}
