using Application.Common.Logging;
using Serilog;

namespace Infrastructure.Logging;

public class LoggerManager : ILoggerManager
{
    public void LogInfo(string message, params object[] args)
    {
        Log.Information(message, args);
    }

    public void LogWarning(string message, params object[] args)
    {
        Log.Warning(message, args);
    }

    public void LogError(string message, Exception ex, params object[] args)
    {
        Log.Error(ex, message, args);
    }
}
