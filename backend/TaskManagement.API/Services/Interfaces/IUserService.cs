using TaskManagement.API.DTOs.Users;
using TaskManagement.API.Models.Enums;

namespace TaskManagement.API.Services.Interfaces;

public interface IUserService
{
    Task<UserDto> GetByIdAsync(int userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UserDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<UserDto> UpdateRoleAsync(int targetUserId, UserRole newRole, int actingAdminId, CancellationToken cancellationToken = default);
}
