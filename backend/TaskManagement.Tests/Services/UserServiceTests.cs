using Microsoft.Extensions.Logging;
using Moq;
using TaskManagement.API.Exceptions;
using TaskManagement.API.Models;
using TaskManagement.API.Models.Enums;
using TaskManagement.API.Repositories.Interfaces;
using TaskManagement.API.Services;

namespace TaskManagement.Tests.Services;

public sealed class UserServiceTests
{
    private readonly Mock<IUserRepository> _userRepositoryMock = new();
    private readonly Mock<ILogger<UserService>> _loggerMock = new();

    private UserService CreateSut() => new(_userRepositoryMock.Object, _loggerMock.Object);

    [Fact]
    public async Task GetByIdAsync_WhenUserExists_ReturnsUserDto()
    {
        var user = new User
        {
            Id = 10,
            FullName = "Sara Khan",
            Email = "sara@example.com",
            Role = UserRole.User,
            CreatedAt = DateTime.UtcNow
        };

        _userRepositoryMock
            .Setup(r => r.GetByIdAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        var result = await CreateSut().GetByIdAsync(10, CancellationToken.None);

        Assert.Equal(10, result.Id);
        Assert.Equal("Sara Khan", result.FullName);
        Assert.Equal(UserRole.User, result.Role);
    }

    [Fact]
    public async Task GetByIdAsync_WhenUserMissing_ThrowsNotFoundException()
    {
        _userRepositoryMock
            .Setup(r => r.GetByIdAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => CreateSut().GetByIdAsync(999, CancellationToken.None));
    }

    [Fact]
    public async Task UpdateRoleAsync_WhenDemotingLastAdmin_ThrowsBadRequestException()
    {
        var admin = new User { Id = 1, FullName = "Only Admin", Email = "admin@example.com", Role = UserRole.Admin };
        _userRepositoryMock
            .Setup(r => r.UpdateRoleAtomicAsync(1, UserRole.User, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RoleUpdateResult(admin, UserRole.Admin, Changed: false, LastAdminBlocked: true));

        await Assert.ThrowsAsync<BadRequestException>(() =>
            CreateSut().UpdateRoleAsync(1, UserRole.User, actingAdminId: 1, CancellationToken.None));
    }

    [Fact]
    public async Task UpdateRoleAsync_WhenUserMissing_ThrowsNotFoundException()
    {
        _userRepositoryMock
            .Setup(r => r.UpdateRoleAtomicAsync(404, UserRole.Admin, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RoleUpdateResult(null, UserRole.User, Changed: false, LastAdminBlocked: false));

        await Assert.ThrowsAsync<NotFoundException>(() =>
            CreateSut().UpdateRoleAsync(404, UserRole.Admin, actingAdminId: 1, CancellationToken.None));
    }

    [Fact]
    public async Task UpdateRoleAsync_WhenPromotingUserToAdmin_ReturnsUpdatedUserDto()
    {
        var user = new User { Id = 2, FullName = "Regular User", Email = "user@example.com", Role = UserRole.Admin };
        _userRepositoryMock
            .Setup(r => r.UpdateRoleAtomicAsync(2, UserRole.Admin, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RoleUpdateResult(user, UserRole.User, Changed: true, LastAdminBlocked: false));

        var updated = await CreateSut().UpdateRoleAsync(2, UserRole.Admin, actingAdminId: 1, CancellationToken.None);

        Assert.Equal(UserRole.Admin, updated.Role);
        Assert.Equal(2, updated.Id);
    }
}
