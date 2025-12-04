namespace Application.Common.Logging;

public interface ILoggerManager
{
    void LogInfo(string message, params object[] args);
    void LogWarning(string message, params object[] args);
    void LogError(string message, Exception ex, params object[] args);
}
