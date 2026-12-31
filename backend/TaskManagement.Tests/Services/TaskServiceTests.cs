using Microsoft.Extensions.Logging;
using Moq;
using TaskManagement.API.DTOs.Tasks;
using TaskManagement.API.Exceptions;
using TaskManagement.API.Models;
using TaskManagement.API.Models.Enums;
using TaskManagement.API.Repositories.Interfaces;
using TaskManagement.API.Services;
using TaskManagement.API.Services.Interfaces;

namespace TaskManagement.Tests.Services;

public sealed class TaskServiceTests
{
    private readonly Mock<ITaskRepository> _taskRepositoryMock = new();
    private readonly Mock<IUserRepository> _userRepositoryMock = new();
    private readonly Mock<ITaskRealtimeNotifier> _realtimeNotifierMock = new();
    private readonly Mock<ILogger<TaskService>> _loggerMock = new();

    private TaskService CreateSut() =>
        new(
            _taskRepositoryMock.Object,
            _userRepositoryMock.Object,
            _realtimeNotifierMock.Object,
            _loggerMock.Object);

    [Fact]
    public async Task GetSummaryAsync_ScopesRegularUserAndUnscopesAdmin()
    {
        var userSummary = new TaskSummaryDto { PendingCount = 1, InProgressCount = 2, CompletedCount = 3, TotalCount = 6 };
        var adminSummary = new TaskSummaryDto { PendingCount = 4, InProgressCount = 5, CompletedCount = 6, TotalCount = 15 };

        _taskRepositoryMock.Setup(r => r.GetStatusSummaryAsync(10, It.IsAny<CancellationToken>())).ReturnsAsync(userSummary);
        _taskRepositoryMock.Setup(r => r.GetStatusSummaryAsync(null, It.IsAny<CancellationToken>())).ReturnsAsync(adminSummary);

        var sut = CreateSut();

        Assert.Same(userSummary, await sut.GetSummaryAsync(10, isAdmin: false, CancellationToken.None));
        Assert.Same(adminSummary, await sut.GetSummaryAsync(10, isAdmin: true, CancellationToken.None));
    }

    [Fact]
    public async Task CreateAsync_WithDefaults_CreatesPendingMediumGeneralTask()
    {
        TaskItem? captured = null;
        _taskRepositoryMock
            .Setup(r => r.AddAsync(It.IsAny<TaskItem>(), It.IsAny<CancellationToken>()))
            .Callback<TaskItem, CancellationToken>((t, _) =>
            {
                t.Id = 15;
                captured = t;
            })
            .Returns(Task.CompletedTask);
        _taskRepositoryMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _taskRepositoryMock
            .Setup(r => r.GetByIdWithUsersAsync(15, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => captured);

        var request = new CreateTaskRequestDto { Title = "  Write unit tests  " };

        var result = await CreateSut().CreateAsync(request, currentUserId: 4, isAdmin: false, CancellationToken.None);

        Assert.NotNull(captured);
        Assert.Equal("Write unit tests", result.Title);
        Assert.Equal(TaskItemStatus.Pending, result.Status);
        Assert.Equal(TaskPriority.Medium, result.Priority);
        Assert.Equal("General", result.Category);
        Assert.Equal(4, result.CreatedByUserId);
    }

    [Fact]
    public async Task CreateAsync_WhenRegularUserAssignsOtherUser_ThrowsForbiddenException()
    {
        var request = new CreateTaskRequestDto
        {
            Title = "Delegate work",
            AssignedToUserId = 99
        };

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            CreateSut().CreateAsync(request, currentUserId: 4, isAdmin: false, CancellationToken.None));

        _userRepositoryMock.Verify(r => r.GetByIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_WhenAdminAssignsMissingUser_ThrowsBadRequestException()
    {
        _userRepositoryMock.Setup(r => r.GetByIdAsync(999, It.IsAny<CancellationToken>())).ReturnsAsync((User?)null);

        var request = new CreateTaskRequestDto
        {
            Title = "Assigned task",
            AssignedToUserId = 999
        };

        await Assert.ThrowsAsync<BadRequestException>(() =>
            CreateSut().CreateAsync(request, currentUserId: 1, isAdmin: true, CancellationToken.None));
    }

    [Fact]
    public async Task GetByIdAsync_WhenRegularUserAccessesUnrelatedTask_ThrowsForbiddenException()
    {
        var task = new TaskItem { Id = 8, Title = "Other task", CreatedByUserId = 2, AssignedToUserId = 3 };
        _taskRepositoryMock.Setup(r => r.GetByIdWithUsersAsync(8, It.IsAny<CancellationToken>())).ReturnsAsync(task);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            CreateSut().GetByIdAsync(8, currentUserId: 5, isAdmin: false, CancellationToken.None));
    }

    [Fact]
    public async Task UpdateAsync_WhenAssigneeUpdatesTask_SavesChangesAndReturnsDto()
    {
        var task = new TaskItem
        {
            Id = 12,
            Title = "Old title",
            Status = TaskItemStatus.Pending,
            Priority = TaskPriority.Medium,
            Category = "Backend",
            CreatedByUserId = 1,
            AssignedToUserId = 5
        };

        _taskRepositoryMock.Setup(r => r.GetByIdWithUsersAsync(12, It.IsAny<CancellationToken>())).ReturnsAsync(task);
        _taskRepositoryMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var request = new UpdateTaskRequestDto
        {
            Title = "Updated title",
            Description = "Done details",
            Status = TaskItemStatus.Completed,
            Priority = TaskPriority.Low,
            Category = "QA",
            AssignedToUserId = 5
        };

        var updated = await CreateSut().UpdateAsync(12, request, currentUserId: 5, isAdmin: false, CancellationToken.None);

        Assert.Equal("Updated title", updated.Title);
        Assert.Equal(TaskItemStatus.Completed, updated.Status);
        Assert.Equal(TaskPriority.Low, updated.Priority);
        Assert.Equal("QA", updated.Category);
        Assert.NotNull(task.UpdatedAt);
    }

    [Fact]
    public async Task DeleteAsync_WhenAssigneeIsNotCreatorOrAdmin_ThrowsForbiddenException()
    {
        var task = new TaskItem { Id = 20, Title = "Created by Admin", CreatedByUserId = 1, AssignedToUserId = 5 };
        _taskRepositoryMock.Setup(r => r.GetByIdWithUsersAsync(20, It.IsAny<CancellationToken>())).ReturnsAsync(task);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            CreateSut().DeleteAsync(20, currentUserId: 5, isAdmin: false, CancellationToken.None));

        _taskRepositoryMock.Verify(r => r.Remove(It.IsAny<TaskItem>()), Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_WhenCreatorDeletesTask_RemovesAndSaves()
    {
        var task = new TaskItem { Id = 21, Title = "My task", CreatedByUserId = 5 };
        _taskRepositoryMock.Setup(r => r.GetByIdWithUsersAsync(21, It.IsAny<CancellationToken>())).ReturnsAsync(task);
        _taskRepositoryMock.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        await CreateSut().DeleteAsync(21, currentUserId: 5, isAdmin: false, CancellationToken.None);

        _taskRepositoryMock.Verify(r => r.Remove(task), Times.Once);
        _taskRepositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetTasksAsync_WhenDueAfterExceedsDueBefore_ThrowsBadRequestException()
    {
        var filter = new TaskFilterQueryDto
        {
            DueAfter = new DateTime(2027, 2, 1, 0, 0, 0, DateTimeKind.Utc),
            DueBefore = new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        };

        await Assert.ThrowsAsync<BadRequestException>(() =>
            CreateSut().GetTasksAsync(filter, currentUserId: 1, isAdmin: true, CancellationToken.None));
    }
}
