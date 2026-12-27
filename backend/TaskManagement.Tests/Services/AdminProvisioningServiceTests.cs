using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Moq;
using TaskManagement.API.Exceptions;
using TaskManagement.API.Models;
using TaskManagement.API.Models.Enums;
using TaskManagement.API.Repositories.Interfaces;
using TaskManagement.API.Services;

namespace TaskManagement.Tests.Services;

public sealed class AdminProvisioningServiceTests
{
    private readonly Mock<IUserRepository> _userRepositoryMock = new();
    private readonly Mock<IPasswordHasher<User>> _passwordHasherMock = new();
    private readonly Mock<ILogger<AdminProvisioningService>> _loggerMock = new();

    private AdminProvisioningService CreateSut() =>
        new(_userRepositoryMock.Object, _passwordHasherMock.Object, _loggerMock.Object);

    [Fact]
    public async Task ProvisionAdminAsync_WhenUserDoesNotExist_CreatesAdminAccount()
    {
        _userRepositoryMock
            .Setup(r => r.GetByEmailAsync("admin@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);
        _passwordHasherMock
            .Setup(h => h.HashPassword(It.IsAny<User>(), "StrongPass123!"))
            .Returns("hashed");

        User? created = null;
        _userRepositoryMock
            .Setup(r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Callback<User, CancellationToken>((u, _) =>
            {
                u.Id = 1;
                created = u;
            })
            .Returns(Task.CompletedTask);
        _userRepositoryMock
            .Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var result = await CreateSut().ProvisionAdminAsync(
            "ADMIN@Example.com",
            "System Admin",
            "StrongPass123!",
            CancellationToken.None);

        Assert.NotNull(created);
        Assert.Equal(UserRole.Admin, created.Role);
        Assert.NotEqual(Guid.Empty, created.SecurityStamp);
        Assert.Equal("admin@example.com", result.Email);
        Assert.Equal(UserRole.Admin, result.Role);
    }

    [Fact]
    public async Task ProvisionAdminAsync_WhenRegularUserExists_PromotesAndRotatesSecurityStamp()
    {
        var originalStamp = Guid.NewGuid();
        var existing = new User
        {
            Id = 3,
            FullName = "Existing User",
            Email = "user@example.com",
            Role = UserRole.User,
            SecurityStamp = originalStamp
        };

        _userRepositoryMock
            .Setup(r => r.GetByEmailAsync("user@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);
        _userRepositoryMock
            .Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var result = await CreateSut().ProvisionAdminAsync(
            "user@example.com",
            null,
            null,
            CancellationToken.None);

        Assert.Equal(UserRole.Admin, result.Role);
        Assert.NotEqual(originalStamp, existing.SecurityStamp);
        _userRepositoryMock.Verify(r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ProvisionAdminAsync_WhenCreatingNewAdminWithShortPassword_ThrowsBadRequestException()
    {
        _userRepositoryMock
            .Setup(r => r.GetByEmailAsync("admin@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        await Assert.ThrowsAsync<BadRequestException>(() =>
            CreateSut().ProvisionAdminAsync("admin@example.com", "Admin", "short", CancellationToken.None));
    }
}
