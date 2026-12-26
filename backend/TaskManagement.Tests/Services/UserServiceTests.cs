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
        _userRepositoryMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(admin);
        _userRepositoryMock.Setup(r => r.CountByRoleAsync(UserRole.Admin, It.IsAny<CancellationToken>())).ReturnsAsync(1);

        await Assert.ThrowsAsync<BadRequestException>(() =>
            CreateSut().UpdateRoleAsync(1, UserRole.User, actingAdminId: 1, CancellationToken.None));

        _userRepositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateRoleAsync_WhenPromotingUserToAdmin_UpdatesAndSaves()
    {
        var user = new User { Id = 2, FullName = "Regular User", Email = "user@example.com", Role = UserRole.User };
        _userRepositoryMock.Setup(r => r.GetByIdAsync(2, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _userRepositoryMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var updated = await CreateSut().UpdateRoleAsync(2, UserRole.Admin, actingAdminId: 1, CancellationToken.None);

        Assert.Equal(UserRole.Admin, updated.Role);
        Assert.NotNull(user.UpdatedAt);
        _userRepositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
