using Microsoft.AspNetCore.SignalR;
using TaskManagement.API.DTOs.Tasks;
using TaskManagement.API.Hubs;
using TaskManagement.API.Services.Interfaces;

namespace TaskManagement.API.Services;

public sealed class TaskRealtimeNotifier : ITaskRealtimeNotifier
{
    public const string TaskCreatedEvent = "TaskCreated";
    public const string TaskUpdatedEvent = "TaskUpdated";
    public const string TaskDeletedEvent = "TaskDeleted";

    private readonly IHubContext<TaskHub> _hubContext;
    private readonly ILogger<TaskRealtimeNotifier> _logger;

    public TaskRealtimeNotifier(
        IHubContext<TaskHub> hubContext,
        ILogger<TaskRealtimeNotifier> logger)
    {
        ArgumentNullException.ThrowIfNull(hubContext);
        ArgumentNullException.ThrowIfNull(logger);

        _hubContext = hubContext;
        _logger = logger;
    }

    public Task NotifyTaskCreatedAsync(TaskDto task, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(task);
        var groups = BuildTargetGroups(task.CreatedByUserId, task.AssignedToUserId, null);
        return SendSafeAsync(groups, TaskCreatedEvent, task, task.Id, cancellationToken);
    }

    public Task NotifyTaskUpdatedAsync(
        TaskDto task,
        int? previousAssigneeUserId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(task);
        var groups = BuildTargetGroups(task.CreatedByUserId, task.AssignedToUserId, previousAssigneeUserId);
        return SendSafeAsync(groups, TaskUpdatedEvent, task, task.Id, cancellationToken);
    }

    public Task NotifyTaskDeletedAsync(
        int taskId,
        int createdByUserId,
        int? assignedToUserId,
        CancellationToken cancellationToken = default)
    {
        var groups = BuildTargetGroups(createdByUserId, assignedToUserId, null);
        return SendSafeAsync(groups, TaskDeletedEvent, new { id = taskId }, taskId, cancellationToken);
    }

    private async Task SendSafeAsync(
        IReadOnlyList<string> groups,
        string eventName,
        object payload,
        int taskId,
        CancellationToken cancellationToken)
    {
        try
        {
            await _hubContext.Clients
                .Groups(groups)
                .SendAsync(eventName, payload, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(
                ex,
                "Failed to publish SignalR event {EventName} for task {TaskId}.",
                eventName,
                taskId);
        }
    }

    private static IReadOnlyList<string> BuildTargetGroups(
        int createdByUserId,
        int? assignedToUserId,
        int? previousAssigneeUserId)
    {
        var groups = new HashSet<string>(StringComparer.Ordinal)
        {
            TaskHub.AdminsGroup,
            TaskHub.UserGroup(createdByUserId)
        };

        if (assignedToUserId.HasValue)
        {
            groups.Add(TaskHub.UserGroup(assignedToUserId.Value));
        }

        if (previousAssigneeUserId.HasValue)
        {
            groups.Add(TaskHub.UserGroup(previousAssigneeUserId.Value));
        }

        return groups.ToList();
    }
}
