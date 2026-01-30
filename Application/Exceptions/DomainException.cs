namespace Application.Exceptions;

public class DomainException : Exception
{
    public string UserMessage { get; }
    public string LogMessage { get; }
    public string? ErrorCode { get; }
    public int StatusCode { get; }

    public DomainException(
        string userMessage,
        string? logMessage = null,
        string? errorCode = null,
        int statusCode = 400)
        : base(userMessage)
    {
        UserMessage = userMessage;
        LogMessage = logMessage ?? userMessage;
        ErrorCode = errorCode;
        StatusCode = statusCode;
    }
}
