using Microsoft.EntityFrameworkCore;
using TaskManagement.API.Data;
using TaskManagement.API.DTOs.Tasks;
using TaskManagement.API.Models;
using TaskManagement.API.Models.Enums;
using TaskManagement.API.Repositories.Interfaces;

namespace TaskManagement.API.Repositories;

public sealed class TaskRepository : ITaskRepository
{
    private readonly AppDbContext _dbContext;

    public TaskRepository(AppDbContext dbContext)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        _dbContext = dbContext;
    }

    public Task<IReadOnlyList<TaskItem>> GetAllAsync(
        TaskFilterQueryDto filter,
        int? scopedUserId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filter);
        return GetAllInternalAsync(filter, scopedUserId, cancellationToken);
    }

    public Task<TaskItem?> GetByIdWithUsersAsync(int id, CancellationToken cancellationToken = default)
    {
        return _dbContext.Tasks
            .Include(t => t.AssignedToUser)
            .Include(t => t.CreatedByUser)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
    }

    public async Task<TaskSummaryDto> GetStatusSummaryAsync(
        int? scopedUserId,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Tasks.AsNoTracking();

        if (scopedUserId.HasValue)
        {
            var userId = scopedUserId.Value;
            query = query.Where(t => t.CreatedByUserId == userId || t.AssignedToUserId == userId);
        }

        var grouped = await query
            .GroupBy(t => t.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        var pending = grouped.FirstOrDefault(x => x.Status == TaskItemStatus.Pending)?.Count ?? 0;
        var inProgress = grouped.FirstOrDefault(x => x.Status == TaskItemStatus.InProgress)?.Count ?? 0;
        var completed = grouped.FirstOrDefault(x => x.Status == TaskItemStatus.Completed)?.Count ?? 0;

        return new TaskSummaryDto
        {
            PendingCount = pending,
            InProgressCount = inProgress,
            CompletedCount = completed,
            TotalCount = pending + inProgress + completed
        };
    }

    public Task AddAsync(TaskItem task, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(task);
        return AddInternalAsync(task, cancellationToken);
    }

    public void Remove(TaskItem task)
    {
        ArgumentNullException.ThrowIfNull(task);
        _dbContext.Tasks.Remove(task);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<IReadOnlyList<TaskItem>> GetAllInternalAsync(
        TaskFilterQueryDto filter,
        int? scopedUserId,
        CancellationToken cancellationToken)
    {
        var query = _dbContext.Tasks
            .AsNoTracking()
            .Include(t => t.AssignedToUser)
            .Include(t => t.CreatedByUser)
            .AsQueryable();

        if (scopedUserId.HasValue)
        {
            var userId = scopedUserId.Value;
            query = query.Where(t => t.CreatedByUserId == userId || t.AssignedToUserId == userId);
        }

        if (filter.Status.HasValue)
        {
            query = query.Where(t => t.Status == filter.Status.Value);
        }

        if (filter.Priority.HasValue)
        {
            query = query.Where(t => t.Priority == filter.Priority.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Category))
        {
            var normalizedCategory = filter.Category.Trim().ToLowerInvariant();
            query = query.Where(t => t.Category.ToLower() == normalizedCategory);
        }

        if (filter.AssignedToUserId.HasValue)
        {
            query = query.Where(t => t.AssignedToUserId == filter.AssignedToUserId.Value);
        }

        if (filter.DueAfter.HasValue)
        {
            query = query.Where(t => t.DueDate.HasValue && t.DueDate.Value >= filter.DueAfter.Value);
        }

        if (filter.DueBefore.HasValue)
        {
            query = query.Where(t => t.DueDate.HasValue && t.DueDate.Value <= filter.DueBefore.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim().ToLowerInvariant();
            query = query.Where(t =>
                t.Title.ToLower().Contains(term) ||
                (t.Description != null && t.Description.ToLower().Contains(term)) ||
                t.Category.ToLower().Contains(term));
        }

        return await query
            .OrderBy(t => t.DueDate == null)
            .ThenBy(t => t.DueDate)
            .ThenByDescending(t => t.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    private async Task AddInternalAsync(TaskItem task, CancellationToken cancellationToken)
    {
        await _dbContext.Tasks.AddAsync(task, cancellationToken);
    }
}
