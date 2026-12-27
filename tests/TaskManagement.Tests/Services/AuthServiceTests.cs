using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Moq;
using TaskManagement.API.DTOs.Auth;
using TaskManagement.API.Exceptions;
using TaskManagement.API.Models;
using TaskManagement.API.Models.Enums;
using TaskManagement.API.Repositories.Interfaces;
using TaskManagement.API.Services;
using TaskManagement.API.Services.Interfaces;

namespace TaskManagement.Tests.Services;

public sealed class AuthServiceTests
{
    private readonly Mock<IUserRepository> _userRepositoryMock = new();
    private readonly Mock<IPasswordHasher<User>> _passwordHasherMock = new();
    private readonly Mock<IJwtTokenGenerator> _jwtTokenGeneratorMock = new();
    private readonly Mock<ILogger<AuthService>> _loggerMock = new();

    private AuthService CreateSut() =>
        new(
            _userRepositoryMock.Object,
            _passwordHasherMock.Object,
            _jwtTokenGeneratorMock.Object,
            _loggerMock.Object);

    [Fact]
    public async Task RegisterAsync_WithValidRequest_CreatesRegularUserAndReturnsToken()
    {
        var request = new RegisterRequestDto
        {
            FullName = "  Alice Smith  ",
            Email = "  Alice@Example.COM ",
            Password = "Password123!"
        };

        User? capturedUser = null;
        _userRepositoryMock
            .Setup(r => r.ExistsByEmailAsync("alice@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _passwordHasherMock
            .Setup(h => h.HashPassword(It.IsAny<User>(), request.Password))
            .Returns("hashed-password");
        _userRepositoryMock
            .Setup(r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Callback<User, CancellationToken>((u, _) =>
            {
                u.Id = 7;
                capturedUser = u;
            })
            .Returns(Task.CompletedTask);
        _userRepositoryMock
            .Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var expiry = DateTime.UtcNow.AddHours(1);
        _jwtTokenGeneratorMock
            .Setup(g => g.GenerateToken(It.IsAny<User>()))
            .Returns(("jwt-token-value", expiry));

        var sut = CreateSut();
        var result = await sut.RegisterAsync(request, CancellationToken.None);

        Assert.NotNull(capturedUser);
        Assert.Equal("Alice Smith", capturedUser.FullName);
        Assert.Equal("alice@example.com", capturedUser.Email);
        Assert.Equal("hashed-password", capturedUser.PasswordHash);
        Assert.Equal(UserRole.User, capturedUser.Role);
        Assert.Equal("jwt-token-value", result.AccessToken);
        Assert.Equal(expiry, result.ExpiresAtUtc);
        Assert.Equal(7, result.User.Id);
        Assert.Equal(UserRole.User, result.User.Role);
    }

    [Fact]
    public async Task RegisterAsync_WhenEmailAlreadyExists_ThrowsConflictException()
    {
        var request = new RegisterRequestDto
        {
            FullName = "Alice Smith",
            Email = "alice@example.com",
            Password = "Password123!"
        };

        _userRepositoryMock
            .Setup(r => r.ExistsByEmailAsync("alice@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var sut = CreateSut();

        await Assert.ThrowsAsync<ConflictException>(() => sut.RegisterAsync(request, CancellationToken.None));
        _userRepositoryMock.Verify(r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RegisterAsync_WhenTrimmedNameShorterThanTwoChars_ThrowsBadRequestBeforeRepositoryCall()
    {
        var request = new RegisterRequestDto
        {
            FullName = " A ",
            Email = "alice@example.com",
            Password = "Password123!"
        };

        var sut = CreateSut();

        await Assert.ThrowsAsync<BadRequestException>(() => sut.RegisterAsync(request, CancellationToken.None));
        _userRepositoryMock.Verify(
            r => r.ExistsByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task LoginAsync_WithValidCredentials_ReturnsAuthResponse()
    {
        var user = new User
        {
            Id = 5,
            FullName = "Bob Admin",
            Email = "bob@example.com",
            PasswordHash = "stored-hash",
            Role = UserRole.Admin
        };

        _userRepositoryMock
            .Setup(r => r.GetByEmailAsync("bob@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _passwordHasherMock
            .Setup(h => h.VerifyHashedPassword(user, "stored-hash", "Password123!"))
            .Returns(PasswordVerificationResult.Success);

        var expiry = DateTime.UtcNow.AddHours(1);
        _jwtTokenGeneratorMock
            .Setup(g => g.GenerateToken(user))
            .Returns(("signed-jwt", expiry));

        var sut = CreateSut();
        var result = await sut.LoginAsync(
            new LoginRequestDto { Email = "BOB@Example.com", Password = "Password123!" },
            CancellationToken.None);

        Assert.Equal("signed-jwt", result.AccessToken);
        Assert.Equal(UserRole.Admin, result.User.Role);
        Assert.Equal(5, result.User.Id);
    }

    [Fact]
    public async Task LoginAsync_WithWrongPassword_ThrowsUnauthorizedException()
    {
        var user = new User
        {
            Id = 5,
            Email = "bob@example.com",
            PasswordHash = "stored-hash"
        };

        _userRepositoryMock
            .Setup(r => r.GetByEmailAsync("bob@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _passwordHasherMock
            .Setup(h => h.VerifyHashedPassword(user, "stored-hash", "WrongPass"))
            .Returns(PasswordVerificationResult.Failed);

        var sut = CreateSut();

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            sut.LoginAsync(new LoginRequestDto { Email = "bob@example.com", Password = "WrongPass" }, CancellationToken.None));
    }

    [Fact]
    public async Task LoginAsync_WhenUserDoesNotExist_ThrowsUnauthorizedException()
    {
        _userRepositoryMock
            .Setup(r => r.GetByEmailAsync("missing@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        var sut = CreateSut();

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            sut.LoginAsync(new LoginRequestDto { Email = "missing@example.com", Password = "Password123!" }, CancellationToken.None));
    }
}
