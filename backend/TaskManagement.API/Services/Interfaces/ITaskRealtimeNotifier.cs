using TaskManagement.API.DTOs.Tasks;

namespace TaskManagement.API.Services.Interfaces;

public interface ITaskRealtimeNotifier
{
    Task NotifyTaskCreatedAsync(TaskDto task, CancellationToken cancellationToken = default);
    Task NotifyTaskUpdatedAsync(TaskDto task, int? previousAssigneeUserId, CancellationToken cancellationToken = default);
    Task NotifyTaskDeletedAsync(int taskId, int createdByUserId, int? assignedToUserId, CancellationToken cancellationToken = default);
}
