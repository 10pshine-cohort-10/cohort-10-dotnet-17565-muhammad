using TaskManagement.API.DTOs.Tasks;
using TaskManagement.API.Exceptions;
using TaskManagement.API.Models;
using TaskManagement.API.Models.Enums;
using TaskManagement.API.Repositories.Interfaces;
using TaskManagement.API.Services.Interfaces;

namespace TaskManagement.API.Services;

public sealed class TaskService : ITaskService
{
    private const string DefaultCategory = "General";

    private readonly ITaskRepository _taskRepository;
    private readonly IUserRepository _userRepository;
    private readonly ITaskRealtimeNotifier _realtimeNotifier;
    private readonly ILogger<TaskService> _logger;

    public TaskService(
        ITaskRepository taskRepository,
        IUserRepository userRepository,
        ITaskRealtimeNotifier realtimeNotifier,
        ILogger<TaskService> logger)
    {
        ArgumentNullException.ThrowIfNull(taskRepository);
        ArgumentNullException.ThrowIfNull(userRepository);
        ArgumentNullException.ThrowIfNull(realtimeNotifier);
        ArgumentNullException.ThrowIfNull(logger);

        _taskRepository = taskRepository;
        _userRepository = userRepository;
        _realtimeNotifier = realtimeNotifier;
        _logger = logger;
    }

    public Task<IReadOnlyList<TaskDto>> GetTasksAsync(
        TaskFilterQueryDto filter,
        int currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filter);
        return GetTasksInternalAsync(filter, currentUserId, isAdmin, cancellationToken);
    }

    public Task<TaskSummaryDto> GetSummaryAsync(
        int currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        int? scopedUserId = isAdmin ? null : currentUserId;
        return _taskRepository.GetStatusSummaryAsync(scopedUserId, cancellationToken);
    }

    public async Task<TaskDto> GetByIdAsync(
        int taskId,
        int currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var task = await _taskRepository.GetByIdWithUsersAsync(taskId, cancellationToken)
            ?? throw new NotFoundException($"Task with ID {taskId} was not found.");

        EnsureCanViewOrEdit(task, currentUserId, isAdmin);
        return MapToDto(task);
    }

    public Task<TaskDto> CreateAsync(
        CreateTaskRequestDto request,
        int currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        return CreateInternalAsync(request, currentUserId, isAdmin, cancellationToken);
    }

    public Task<TaskDto> UpdateAsync(
        int taskId,
        UpdateTaskRequestDto request,
        int currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        return UpdateInternalAsync(taskId, request, currentUserId, isAdmin, cancellationToken);
    }

    public async Task DeleteAsync(
        int taskId,
        int currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var task = await _taskRepository.GetByIdWithUsersAsync(taskId, cancellationToken)
            ?? throw new NotFoundException($"Task with ID {taskId} was not found.");

        if (!isAdmin && task.CreatedByUserId != currentUserId)
        {
            throw new ForbiddenException("Only the task creator or an administrator can delete this task.");
        }

        var createdByUserId = task.CreatedByUserId;
        var assignedToUserId = task.AssignedToUserId;
        var deletedTaskId = task.Id;

        _taskRepository.Remove(task);
        await _taskRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "User {UserId} deleted task {TaskId} ({Title}).",
            currentUserId,
            deletedTaskId,
            task.Title);

        await _realtimeNotifier.NotifyTaskDeletedAsync(
            deletedTaskId,
            createdByUserId,
            assignedToUserId,
            cancellationToken);
    }

    private async Task<IReadOnlyList<TaskDto>> GetTasksInternalAsync(
        TaskFilterQueryDto filter,
        int currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        if (filter.DueAfter.HasValue && filter.DueBefore.HasValue && filter.DueAfter.Value > filter.DueBefore.Value)
        {
            throw new BadRequestException("DueAfter date cannot be later than DueBefore date.");
        }

        int? scopedUserId = isAdmin ? null : currentUserId;
        var tasks = await _taskRepository.GetAllAsync(filter, scopedUserId, cancellationToken);
        return tasks.Select(MapToDto).ToList();
    }

    private async Task<TaskDto> CreateInternalAsync(
        CreateTaskRequestDto request,
        int currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var title = NormalizeRequiredField(request.Title, "Task title is required.");
        var category = string.IsNullOrWhiteSpace(request.Category) ? DefaultCategory : request.Category.Trim();
        var description = NormalizeOptionalField(request.Description);

        if (request.AssignedToUserId.HasValue)
        {
            if (!isAdmin && request.AssignedToUserId.Value != currentUserId)
            {
                throw new ForbiddenException("Only administrators can assign tasks to other users.");
            }

            var assignee = await _userRepository.GetByIdAsync(request.AssignedToUserId.Value, cancellationToken);
            if (assignee is null)
            {
                throw new BadRequestException($"Assigned user with ID {request.AssignedToUserId.Value} does not exist.");
            }
        }

        var task = new TaskItem
        {
            Title = title,
            Description = description,
            Status = request.Status ?? TaskItemStatus.Pending,
            Priority = request.Priority ?? TaskPriority.Medium,
            Category = category,
            DueDate = request.DueDate,
            AssignedToUserId = request.AssignedToUserId,
            CreatedByUserId = currentUserId,
            CreatedAt = DateTime.UtcNow
        };

        await _taskRepository.AddAsync(task, cancellationToken);
        await _taskRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "User {UserId} created task {TaskId} ({Title}) with status {Status} and priority {Priority}.",
            currentUserId,
            task.Id,
            task.Title,
            task.Status,
            task.Priority);

        var loaded = await _taskRepository.GetByIdWithUsersAsync(task.Id, cancellationToken) ?? task;
        var dto = MapToDto(loaded);
        await _realtimeNotifier.NotifyTaskCreatedAsync(dto, cancellationToken);
        return dto;
    }

    private async Task<TaskDto> UpdateInternalAsync(
        int taskId,
        UpdateTaskRequestDto request,
        int currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var task = await _taskRepository.GetByIdWithUsersAsync(taskId, cancellationToken)
            ?? throw new NotFoundException($"Task with ID {taskId} was not found.");

        EnsureCanViewOrEdit(task, currentUserId, isAdmin);

        var title = NormalizeRequiredField(request.Title, "Task title is required.");
        var category = NormalizeRequiredField(request.Category, "Task category is required.");
        var description = NormalizeOptionalField(request.Description);
        var previousAssigneeUserId = task.AssignedToUserId;

        var assigneeChanged = request.AssignedToUserId != task.AssignedToUserId;
        if (assigneeChanged && request.AssignedToUserId.HasValue)
        {
            if (!isAdmin && request.AssignedToUserId.Value != currentUserId)
            {
                throw new ForbiddenException("Only administrators can assign tasks to other users.");
            }

            var assignee = await _userRepository.GetByIdAsync(request.AssignedToUserId.Value, cancellationToken);
            if (assignee is null)
            {
                throw new BadRequestException($"Assigned user with ID {request.AssignedToUserId.Value} does not exist.");
            }
        }

        task.Title = title;
        task.Description = description;
        task.Status = request.Status;
        task.Priority = request.Priority;
        task.Category = category;
        task.DueDate = request.DueDate;
        task.AssignedToUserId = request.AssignedToUserId;
        task.UpdatedAt = DateTime.UtcNow;

        await _taskRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "User {UserId} updated task {TaskId} ({Title}) to status {Status}, priority {Priority}.",
            currentUserId,
            task.Id,
            task.Title,
            task.Status,
            task.Priority);

        var loaded = await _taskRepository.GetByIdWithUsersAsync(task.Id, cancellationToken) ?? task;
        var dto = MapToDto(loaded);
        await _realtimeNotifier.NotifyTaskUpdatedAsync(dto, previousAssigneeUserId, cancellationToken);
        return dto;
    }

    private static void EnsureCanViewOrEdit(TaskItem task, int currentUserId, bool isAdmin)
    {
        if (!isAdmin && task.CreatedByUserId != currentUserId && task.AssignedToUserId != currentUserId)
        {
            throw new ForbiddenException("You do not have permission to access this task.");
        }
    }

    private static string NormalizeRequiredField(string value, string errorMessage)
    {
        var trimmed = value?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            throw new BadRequestException(errorMessage);
        }

        return trimmed;
    }

    private static string? NormalizeOptionalField(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrWhiteSpace(trimmed) ? null : trimmed;
    }

    private static TaskDto MapToDto(TaskItem task) =>
        new()
        {
            Id = task.Id,
            Title = task.Title,
            Description = task.Description,
            Status = task.Status,
            Priority = task.Priority,
            Category = task.Category,
            DueDate = task.DueDate,
            AssignedToUserId = task.AssignedToUserId,
            AssignedToUserName = task.AssignedToUser?.FullName,
            AssignedToUserEmail = task.AssignedToUser?.Email,
            CreatedByUserId = task.CreatedByUserId,
            CreatedByUserName = task.CreatedByUser?.FullName,
            CreatedAt = task.CreatedAt,
            UpdatedAt = task.UpdatedAt
        };
}
