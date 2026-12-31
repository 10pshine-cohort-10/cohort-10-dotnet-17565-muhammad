using Microsoft.AspNetCore.Http;

namespace TaskManagement.API.Exceptions;

public sealed class NotFoundException : AppException
{
    public NotFoundException(string message)
        : base(message, StatusCodes.Status404NotFound)
    {
    }
}
