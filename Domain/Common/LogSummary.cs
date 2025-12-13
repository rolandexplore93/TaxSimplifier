namespace Domain.Common;

public class LogSummary
{
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public object? RequestData { get; set; }
    public Guid? CorrelationId { get; set; }
    public string? Details { get; set; } // For audit log details
}
