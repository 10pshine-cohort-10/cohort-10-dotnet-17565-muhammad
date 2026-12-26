using TaskManagement.API.DTOs.Users;
using TaskManagement.API.Exceptions;
using TaskManagement.API.Models;
using TaskManagement.API.Models.Enums;
using TaskManagement.API.Repositories.Interfaces;
using TaskManagement.API.Services.Interfaces;

namespace TaskManagement.API.Services;

public sealed class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    private readonly ILogger<UserService> _logger;

    public UserService(IUserRepository userRepository, ILogger<UserService> logger)
    {
        ArgumentNullException.ThrowIfNull(userRepository);
        ArgumentNullException.ThrowIfNull(logger);

        _userRepository = userRepository;
        _logger = logger;
    }

    public async Task<UserDto> GetByIdAsync(int userId, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException($"User with ID {userId} was not found.");

        return MapToDto(user);
    }

    public async Task<IReadOnlyList<UserDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var users = await _userRepository.GetAllAsync(cancellationToken);
        return users.Select(MapToDto).ToList();
    }

    public async Task<UserDto> UpdateRoleAsync(
        int targetUserId,
        UserRole newRole,
        int actingAdminId,
        CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdAsync(targetUserId, cancellationToken)
            ?? throw new NotFoundException($"User with ID {targetUserId} was not found.");

        if (user.Role == newRole)
        {
            return MapToDto(user);
        }

        if (user.Role == UserRole.Admin && newRole != UserRole.Admin)
        {
            var adminCount = await _userRepository.CountByRoleAsync(UserRole.Admin, cancellationToken);
            if (adminCount <= 1)
            {
                throw new BadRequestException("Cannot demote the last remaining administrator.");
            }
        }

        var previousRole = user.Role;
        user.Role = newRole;
        user.UpdatedAt = DateTime.UtcNow;

        await _userRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Admin {AdminId} updated user {TargetUserId} role from {PreviousRole} to {NewRole}.",
            actingAdminId,
            targetUserId,
            previousRole,
            newRole);

        return MapToDto(user);
    }

    private static UserDto MapToDto(User user) =>
        new()
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role,
            CreatedAt = user.CreatedAt
        };
}
