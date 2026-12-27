using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using TaskManagement.API.DTOs.Users;
using TaskManagement.API.Exceptions;
using TaskManagement.API.Models;
using TaskManagement.API.Models.Enums;
using TaskManagement.API.Repositories.Interfaces;
using TaskManagement.API.Services.Interfaces;

namespace TaskManagement.API.Services;

public sealed class AdminProvisioningService : IAdminProvisioningService
{
    private static readonly EmailAddressAttribute EmailValidator = new();

    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly ILogger<AdminProvisioningService> _logger;

    public AdminProvisioningService(
        IUserRepository userRepository,
        IPasswordHasher<User> passwordHasher,
        ILogger<AdminProvisioningService> logger)
    {
        ArgumentNullException.ThrowIfNull(userRepository);
        ArgumentNullException.ThrowIfNull(passwordHasher);
        ArgumentNullException.ThrowIfNull(logger);

        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _logger = logger;
    }

    public Task<UserDto> ProvisionAdminAsync(
        string email,
        string? fullName,
        string? password,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        return ProvisionAdminInternalAsync(email, fullName, password, cancellationToken);
    }

    private async Task<UserDto> ProvisionAdminInternalAsync(
        string email,
        string? fullName,
        string? password,
        CancellationToken cancellationToken)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();
        if (!EmailValidator.IsValid(normalizedEmail))
        {
            throw new BadRequestException("A valid email address is required.");
        }

        var existingUser = await _userRepository.GetByEmailAsync(normalizedEmail, cancellationToken);
        if (existingUser is not null)
        {
            if (existingUser.Role != UserRole.Admin)
            {
                existingUser.Role = UserRole.Admin;
                existingUser.SecurityStamp = Guid.NewGuid();
                existingUser.UpdatedAt = DateTime.UtcNow;
                await _userRepository.SaveChangesAsync(cancellationToken);

                _logger.LogInformation(
                    "Operator promoted existing user {UserId} ({Email}) to Admin.",
                    existingUser.Id,
                    existingUser.Email);
            }

            return MapToDto(existingUser);
        }

        var trimmedName = fullName?.Trim() ?? string.Empty;
        if (trimmedName.Length < 2)
        {
            throw new BadRequestException("Full name must be at least 2 characters when creating a new admin account.");
        }

        if (string.IsNullOrWhiteSpace(password) || password.Length < 8)
        {
            throw new BadRequestException("Password must be at least 8 characters when creating a new admin account.");
        }

        var admin = new User
        {
            FullName = trimmedName,
            Email = normalizedEmail,
            Role = UserRole.Admin,
            SecurityStamp = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow
        };
        admin.PasswordHash = _passwordHasher.HashPassword(admin, password);

        await _userRepository.AddAsync(admin, cancellationToken);
        await _userRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Operator provisioned new Admin user {UserId} ({Email}).",
            admin.Id,
            admin.Email);

        return MapToDto(admin);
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
