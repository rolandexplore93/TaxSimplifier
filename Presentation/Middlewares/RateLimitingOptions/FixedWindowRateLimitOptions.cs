namespace Presentation.Middlewares.RateLimitingOptions;

public class FixedWindowRateLimitOptions
{
    public int MaxRequests { get; set; } = 10;
    public int WindowMinutes { get; set; } = 1;
    public List<string> ProtectedPaths { get; set; } = new();
}

internal class FixedWindowRateLimitEntry
{
    public int Count { get; set; }
    public DateTime WindowStart { get; set; }
}

