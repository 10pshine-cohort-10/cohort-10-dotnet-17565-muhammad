using Microsoft.AspNetCore.Http;

namespace TaskManagement.API.Exceptions;

public sealed class ConflictException : AppException
{
    public ConflictException(string message)
        : base(message, StatusCodes.Status409Conflict)
    {
    }
}
