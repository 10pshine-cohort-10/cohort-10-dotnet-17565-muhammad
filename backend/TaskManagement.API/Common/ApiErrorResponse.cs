namespace TaskManagement.API.Common;

public sealed class ApiErrorResponse
{
    public int StatusCode { get; init; }
    public string Message { get; init; } = string.Empty;
    public string TraceId { get; init; } = string.Empty;
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public string? Details { get; init; }
    public IReadOnlyDictionary<string, string[]>? Errors { get; init; }
}
