using Microsoft.AspNetCore.Http;

namespace TaskManagement.API.Exceptions;

public sealed class BadRequestException : AppException
{
    public BadRequestException(string message, IReadOnlyDictionary<string, string[]>? errors = null)
        : base(message, StatusCodes.Status400BadRequest, errors)
    {
    }
}
