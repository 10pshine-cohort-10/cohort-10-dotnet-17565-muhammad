using System.Security.Claims;
using TaskManagement.API.Exceptions;

namespace TaskManagement.API.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static int GetRequiredUserId(this ClaimsPrincipal principal)
    {
        ArgumentNullException.ThrowIfNull(principal);

        var rawId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(rawId) || !int.TryParse(rawId, out var userId) || userId <= 0)
        {
            throw new UnauthorizedException("User identity claim is missing or invalid.");
        }

        return userId;
    }
}
