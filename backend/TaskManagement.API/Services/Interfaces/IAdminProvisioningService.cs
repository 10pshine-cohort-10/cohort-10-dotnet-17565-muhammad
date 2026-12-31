using TaskManagement.API.DTOs.Users;

namespace TaskManagement.API.Services.Interfaces;

public interface IAdminProvisioningService
{
    Task<UserDto> ProvisionAdminAsync(
        string email,
        string? fullName,
        string? password,
        CancellationToken cancellationToken = default);
}
