using TaskManagement.API.DTOs.Tasks;

namespace TaskManagement.API.Services.Interfaces;

public interface ITaskService
{
    Task<IReadOnlyList<TaskDto>> GetTasksAsync(
        TaskFilterQueryDto filter,
        int currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<TaskSummaryDto> GetSummaryAsync(
        int currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<TaskDto> GetByIdAsync(
        int taskId,
        int currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<TaskDto> CreateAsync(
        CreateTaskRequestDto request,
        int currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<TaskDto> UpdateAsync(
        int taskId,
        UpdateTaskRequestDto request,
        int currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        int taskId,
        int currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);
}
