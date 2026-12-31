namespace TaskManagement.API.Exceptions;

public abstract class AppException : Exception
{
    public int StatusCode { get; }
    public IReadOnlyDictionary<string, string[]>? Errors { get; }

    protected AppException(
        string message,
        int statusCode,
        IReadOnlyDictionary<string, string[]>? errors = null,
        Exception? innerException = null)
        : base(message, innerException)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);
        StatusCode = statusCode;
        Errors = errors;
    }
}
