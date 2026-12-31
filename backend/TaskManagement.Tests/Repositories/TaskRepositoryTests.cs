using Microsoft.EntityFrameworkCore;
using TaskManagement.API.Data;
using TaskManagement.API.DTOs.Tasks;
using TaskManagement.API.Models;
using TaskManagement.API.Models.Enums;
using TaskManagement.API.Repositories;

namespace TaskManagement.Tests.Repositories;

public sealed class TaskRepositoryTests
{
    private static AppDbContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }

    [Fact]
    public async Task GetAllAsync_RespectsUserScopingAndFilters()
    {
        await using var context = CreateInMemoryContext();
        var user1 = new User { FullName = "User One", Email = "u1@example.com", PasswordHash = "h", Role = UserRole.User };
        var user2 = new User { FullName = "User Two", Email = "u2@example.com", PasswordHash = "h", Role = UserRole.User };
        context.Users.AddRange(user1, user2);
        await context.SaveChangesAsync(CancellationToken.None);

        context.Tasks.AddRange(
            new TaskItem
            {
                Title = "Prepare API docs",
                Description = "Swagger and examples",
                Status = TaskItemStatus.Pending,
                Priority = TaskPriority.Low,
                Category = "Backend",
                CreatedByUserId = user1.Id,
                AssignedToUserId = user1.Id
            },
            new TaskItem
            {
                Title = "Build UI table",
                Description = "Task list view",
                Status = TaskItemStatus.InProgress,
                Priority = TaskPriority.High,
                Category = "Frontend",
                CreatedByUserId = user2.Id,
                AssignedToUserId = user1.Id
            },
            new TaskItem
            {
                Title = "Private admin task",
                Status = TaskItemStatus.Completed,
                Priority = TaskPriority.Critical,
                Category = "Ops",
                CreatedByUserId = user2.Id,
                AssignedToUserId = user2.Id
            });
        await context.SaveChangesAsync(CancellationToken.None);

        var repository = new TaskRepository(context);

        var user1Tasks = await repository.GetAllAsync(new TaskFilterQueryDto(), scopedUserId: user1.Id, CancellationToken.None);
        var adminTasks = await repository.GetAllAsync(new TaskFilterQueryDto(), scopedUserId: null, CancellationToken.None);
        var filtered = await repository.GetAllAsync(
            new TaskFilterQueryDto { Status = TaskItemStatus.Pending, Priority = TaskPriority.Low, Category = "backend", Search = "swagger" },
            scopedUserId: user1.Id,
            CancellationToken.None);

        Assert.Equal(2, user1Tasks.Count);
        Assert.Equal(3, adminTasks.Count);
        var single = Assert.Single(filtered);
        Assert.Equal("Prepare API docs", single.Title);
        Assert.Equal(TaskPriority.Low, single.Priority);
    }

    [Fact]
    public async Task GetStatusSummaryAsync_ReturnsScopedForUserAndGlobalForAdmin()
    {
        await using var context = CreateInMemoryContext();
        var user1 = new User { FullName = "User One", Email = "u1@example.com", PasswordHash = "h", Role = UserRole.User };
        var user2 = new User { FullName = "User Two", Email = "u2@example.com", PasswordHash = "h", Role = UserRole.Admin };
        context.Users.AddRange(user1, user2);
        await context.SaveChangesAsync(CancellationToken.None);

        context.Tasks.AddRange(
            new TaskItem { Title = "T1", Status = TaskItemStatus.Pending, CreatedByUserId = user1.Id },
            new TaskItem { Title = "T2", Status = TaskItemStatus.InProgress, CreatedByUserId = user2.Id, AssignedToUserId = user1.Id },
            new TaskItem { Title = "T3", Status = TaskItemStatus.Completed, CreatedByUserId = user2.Id },
            new TaskItem { Title = "T4", Status = TaskItemStatus.Completed, CreatedByUserId = user2.Id });
        await context.SaveChangesAsync(CancellationToken.None);

        var repository = new TaskRepository(context);

        var userSummary = await repository.GetStatusSummaryAsync(scopedUserId: user1.Id, CancellationToken.None);
        var adminSummary = await repository.GetStatusSummaryAsync(scopedUserId: null, CancellationToken.None);

        Assert.Equal(1, userSummary.PendingCount);
        Assert.Equal(1, userSummary.InProgressCount);
        Assert.Equal(0, userSummary.CompletedCount);
        Assert.Equal(2, userSummary.TotalCount);

        Assert.Equal(1, adminSummary.PendingCount);
        Assert.Equal(1, adminSummary.InProgressCount);
        Assert.Equal(2, adminSummary.CompletedCount);
        Assert.Equal(4, adminSummary.TotalCount);
    }
}
