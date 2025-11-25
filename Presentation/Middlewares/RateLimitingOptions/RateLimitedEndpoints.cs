namespace Presentation.Middlewares.RateLimitingOptions;

public static class RateLimitedEndpoints
{
    public static readonly List<string> All = new()
    {
        "/join-waitlist",
    };
}
