using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using TaskManagement.API.Controllers;
using TaskManagement.API.DTOs.Tasks;
using TaskManagement.API.Models.Enums;
using TaskManagement.API.Services.Interfaces;

namespace TaskManagement.Tests.Controllers;

public sealed class TasksControllerTests
{
    private readonly Mock<ITaskService> _taskServiceMock = new();

    private TasksController CreateController(string userId, string role)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId),
            new Claim(ClaimTypes.Role, role)
        };
        return new TasksController(_taskServiceMock.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Bearer"))
                }
            }
        };
    }

    [Fact]
    public async Task GetSummaryAsync_PassesUserIdAndAdminFlag()
    {
        var expected = new TaskSummaryDto { PendingCount = 2, InProgressCount = 1, CompletedCount = 4, TotalCount = 7 };
        _taskServiceMock
            .Setup(s => s.GetSummaryAsync(3, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        var result = await CreateController("3", "Admin").GetSummaryAsync(CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(expected, ok.Value);
    }

    [Fact]
    public async Task CreateAsync_ReturnsCreatedAtRouteWithNewTask()
    {
        var request = new CreateTaskRequestDto { Title = "New task" };
        var expected = new TaskDto { Id = 42, Title = "New task", Status = TaskItemStatus.Pending, Priority = TaskPriority.Medium };

        _taskServiceMock
            .Setup(s => s.CreateAsync(request, 7, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        var result = await CreateController("7", "User").CreateAsync(request, CancellationToken.None);

        var created = Assert.IsType<CreatedAtRouteResult>(result.Result);
        Assert.Equal("GetTaskById", created.RouteName);
        Assert.Equal(42, created.RouteValues?["id"]);
        Assert.Same(expected, created.Value);
    }

    [Fact]
    public async Task DeleteAsync_Returns204NoContent()
    {
        _taskServiceMock
            .Setup(s => s.DeleteAsync(11, 7, false, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var result = await CreateController("7", "User").DeleteAsync(11, CancellationToken.None);

        Assert.IsType<NoContentResult>(result);
    }
}
