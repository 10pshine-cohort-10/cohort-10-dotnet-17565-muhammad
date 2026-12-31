using System.Security.Claims;
using Microsoft.Extensions.Logging;
using Moq;
using TaskManagement.API.Models;
using TaskManagement.API.Models.Enums;
using TaskManagement.API.Repositories.Interfaces;
using TaskManagement.API.Services;

namespace TaskManagement.Tests.Services;

public sealed class TokenValidationServiceTests
{
    private readonly Mock<IUserRepository> _userRepositoryMock = new();
    private readonly Mock<ILogger<TokenValidationService>> _loggerMock = new();

    private TokenValidationService CreateSut() => new(_userRepositoryMock.Object, _loggerMock.Object);

    [Fact]
    public async Task ValidateAndSyncPrincipalAsync_WithMatchingStamp_ReturnsTrueAndSyncsCurrentRole()
    {
        var stamp = Guid.NewGuid();
        var user = new User { Id = 5, Email = "u@example.com", Role = UserRole.User, SecurityStamp = stamp };
        _userRepositoryMock.Setup(r => r.GetByIdAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(user);

        var principal = CreatePrincipal("5", "Admin", stamp.ToString("D"));
        var valid = await CreateSut().ValidateAndSyncPrincipalAsync(principal, CancellationToken.None);

        Assert.True(valid);
        Assert.Equal("User", principal.FindFirstValue(ClaimTypes.Role));
        Assert.False(principal.IsInRole("Admin"));
    }

    [Fact]
    public async Task ValidateAndSyncPrincipalAsync_WhenSecurityStampRotatedAfterDemotion_ReturnsFalse()
    {
        var oldStamp = Guid.NewGuid();
        var newStamp = Guid.NewGuid();
        var user = new User { Id = 5, Email = "u@example.com", Role = UserRole.User, SecurityStamp = newStamp };
        _userRepositoryMock.Setup(r => r.GetByIdAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(user);

        var principal = CreatePrincipal("5", "Admin", oldStamp.ToString("D"));
        var valid = await CreateSut().ValidateAndSyncPrincipalAsync(principal, CancellationToken.None);

        Assert.False(valid);
    }

    [Fact]
    public async Task ValidateAndSyncPrincipalAsync_WhenUserNotFound_ReturnsFalse()
    {
        _userRepositoryMock.Setup(r => r.GetByIdAsync(99, It.IsAny<CancellationToken>())).ReturnsAsync((User?)null);

        var principal = CreatePrincipal("99", "Admin", Guid.NewGuid().ToString("D"));
        var valid = await CreateSut().ValidateAndSyncPrincipalAsync(principal, CancellationToken.None);

        Assert.False(valid);
    }

    private static ClaimsPrincipal CreatePrincipal(string userId, string role, string securityStamp)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId),
            new Claim(ClaimTypes.Role, role),
            new Claim(JwtTokenGenerator.SecurityStampClaimType, securityStamp)
        };
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "Bearer"));
    }
}
