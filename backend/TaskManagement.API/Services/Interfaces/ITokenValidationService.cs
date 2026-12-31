using System.Security.Claims;

namespace TaskManagement.API.Services.Interfaces;

public interface ITokenValidationService
{
    Task<bool> ValidateAndSyncPrincipalAsync(ClaimsPrincipal? principal, CancellationToken cancellationToken = default);
}
