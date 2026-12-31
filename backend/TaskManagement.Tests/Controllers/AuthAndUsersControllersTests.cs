using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using TaskManagement.API.Controllers;
using TaskManagement.API.DTOs.Auth;
using TaskManagement.API.DTOs.Users;
using TaskManagement.API.Exceptions;
using TaskManagement.API.Models.Enums;
using TaskManagement.API.Services.Interfaces;

namespace TaskManagement.Tests.Controllers;

public sealed class AuthAndUsersControllersTests
{
    [Fact]
    public async Task AuthController_RegisterAsync_Returns201CreatedWithPayload()
    {
        var authServiceMock = new Mock<IAuthService>();
        var expected = new AuthResponseDto
        {
            AccessToken = "token-123",
            ExpiresAtUtc = DateTime.UtcNow.AddHours(1),
            User = new UserDto { Id = 1, FullName = "Test User", Email = "test@example.com", Role = UserRole.User }
        };

        var request = new RegisterRequestDto { FullName = "Test User", Email = "test@example.com", Password = "Password123!" };
        authServiceMock
            .Setup(s => s.RegisterAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        var controller = new AuthController(authServiceMock.Object);
        var result = await controller.RegisterAsync(request, CancellationToken.None);

        var objectResult = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status201Created, objectResult.StatusCode);
        Assert.Same(expected, objectResult.Value);
    }

    [Fact]
    public async Task AuthController_LoginAsync_Returns200OkWithPayload()
    {
        var authServiceMock = new Mock<IAuthService>();
        var expected = new AuthResponseDto
        {
            AccessToken = "token-456",
            ExpiresAtUtc = DateTime.UtcNow.AddHours(1),
            User = new UserDto { Id = 2, FullName = "Admin User", Email = "admin@example.com", Role = UserRole.Admin }
        };

        var request = new LoginRequestDto { Email = "admin@example.com", Password = "Password123!" };
        authServiceMock
            .Setup(s => s.LoginAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        var controller = new AuthController(authServiceMock.Object);
        var result = await controller.LoginAsync(request, CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(expected, okResult.Value);
    }

    [Fact]
    public async Task UsersController_GetMeAsync_ReturnsCurrentUserProfile()
    {
        var userServiceMock = new Mock<IUserService>();
        var expected = new UserDto { Id = 12, FullName = "Current User", Email = "me@example.com", Role = UserRole.User };
        userServiceMock.Setup(s => s.GetByIdAsync(12, It.IsAny<CancellationToken>())).ReturnsAsync(expected);

        var controller = CreateUsersController(userServiceMock.Object, userId: "12", role: "User");
        var result = await controller.GetMeAsync(CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(expected, okResult.Value);
    }

    [Fact]
    public async Task UsersController_GetMeAsync_WithoutValidClaim_ThrowsUnauthorizedException()
    {
        var userServiceMock = new Mock<IUserService>();
        var controller = new UsersController(userServiceMock.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity()) }
            }
        };

        await Assert.ThrowsAsync<UnauthorizedException>(() => controller.GetMeAsync(CancellationToken.None));
    }

    [Fact]
    public async Task UsersController_UpdateUserRoleAsync_DelegatesToUserService()
    {
        var userServiceMock = new Mock<IUserService>();
        var expected = new UserDto { Id = 20, FullName = "Promoted User", Email = "p@example.com", Role = UserRole.Admin };
        userServiceMock
            .Setup(s => s.UpdateRoleAsync(20, UserRole.Admin, 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        var controller = CreateUsersController(userServiceMock.Object, userId: "1", role: "Admin");
        var result = await controller.UpdateUserRoleAsync(20, new UpdateUserRoleDto { Role = UserRole.Admin }, CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(expected, okResult.Value);
    }

    private static UsersController CreateUsersController(IUserService userService, string userId, string role)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId),
            new Claim(ClaimTypes.Role, role)
        };
        var identity = new ClaimsIdentity(claims, "TestAuth");
        return new UsersController(userService)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
            }
        };
    }
}
