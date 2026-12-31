using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using Moq;
using TaskManagement.API.DTOs.Tasks;
using TaskManagement.API.Hubs;
using TaskManagement.API.Models.Enums;
using TaskManagement.API.Services;

namespace TaskManagement.Tests.Services;

public sealed class TaskRealtimeNotifierTests
{
    private readonly Mock<IHubContext<TaskHub>> _hubContextMock = new();
    private readonly Mock<IHubClients> _clientsMock = new();
    private readonly Mock<IClientProxy> _clientProxyMock = new();
    private readonly Mock<ILogger<TaskRealtimeNotifier>> _loggerMock = new();

    public TaskRealtimeNotifierTests()
    {
        _hubContextMock.SetupGet(h => h.Clients).Returns(_clientsMock.Object);
    }

    [Fact]
    public async Task NotifyTaskUpdatedAsync_SendsOnlyToAdminCreatorCurrentAndPreviousAssigneeGroups()
    {
        IReadOnlyList<string>? capturedGroups = null;
        _clientsMock
            .Setup(c => c.Groups(It.IsAny<IReadOnlyList<string>>()))
            .Callback<IReadOnlyList<string>>(g => capturedGroups = g)
            .Returns(_clientProxyMock.Object);

        _clientProxyMock
            .Setup(p => p.SendCoreAsync(
                TaskRealtimeNotifier.TaskUpdatedEvent,
                It.IsAny<object?[]>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var notifier = new TaskRealtimeNotifier(_hubContextMock.Object, _loggerMock.Object);
        var task = new TaskDto
        {
            Id = 9,
            Title = "Reassigned task",
            Status = TaskItemStatus.InProgress,
            Priority = TaskPriority.High,
            CreatedByUserId = 1,
            AssignedToUserId = 3
        };

        await notifier.NotifyTaskUpdatedAsync(task, previousAssigneeUserId: 2, CancellationToken.None);

        Assert.NotNull(capturedGroups);
        Assert.Equal(4, capturedGroups.Count);
        Assert.Contains(TaskHub.AdminsGroup, capturedGroups);
        Assert.Contains(TaskHub.UserGroup(1), capturedGroups);
        Assert.Contains(TaskHub.UserGroup(2), capturedGroups);
        Assert.Contains(TaskHub.UserGroup(3), capturedGroups);
    }

    [Fact]
    public async Task NotifyTaskDeletedAsync_WhenSignalRThrows_SwallowsAndLogsWithoutFailing()
    {
        _clientsMock
            .Setup(c => c.Groups(It.IsAny<IReadOnlyList<string>>()))
            .Returns(_clientProxyMock.Object);

        _clientProxyMock
            .Setup(p => p.SendCoreAsync(
                TaskRealtimeNotifier.TaskDeletedEvent,
                It.IsAny<object?[]>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Hub transport error"));

        var notifier = new TaskRealtimeNotifier(_hubContextMock.Object, _loggerMock.Object);

        var exception = await Record.ExceptionAsync(() =>
            notifier.NotifyTaskDeletedAsync(5, createdByUserId: 1, assignedToUserId: 2, CancellationToken.None));

        Assert.Null(exception);
    }
}
