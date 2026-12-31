using TaskManagement.API.DTOs.Tasks;
using TaskManagement.API.Models;

namespace TaskManagement.API.Repositories.Interfaces;

public interface ITaskRepository
{
    Task<IReadOnlyList<TaskItem>> GetAllAsync(
        TaskFilterQueryDto filter,
        int? scopedUserId,
        CancellationToken cancellationToken = default);

    Task<TaskItem?> GetByIdWithUsersAsync(int id, CancellationToken cancellationToken = default);

    Task<TaskSummaryDto> GetStatusSummaryAsync(int? scopedUserId, CancellationToken cancellationToken = default);

    Task AddAsync(TaskItem task, CancellationToken cancellationToken = default);

    void Remove(TaskItem task);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
