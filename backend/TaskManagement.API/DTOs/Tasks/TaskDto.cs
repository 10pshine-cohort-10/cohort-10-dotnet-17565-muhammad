using TaskManagement.API.Models.Enums;

namespace TaskManagement.API.DTOs.Tasks;

public sealed class TaskDto
{
    public int Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string? Description { get; init; }
    public TaskItemStatus Status { get; init; }
    public TaskPriority Priority { get; init; }
    public string Category { get; init; } = string.Empty;
    public DateTime? DueDate { get; init; }

    public int? AssignedToUserId { get; init; }
    public string? AssignedToUserName { get; init; }
    public string? AssignedToUserEmail { get; init; }

    public int CreatedByUserId { get; init; }
    public string? CreatedByUserName { get; init; }

    public DateTime CreatedAt { get; init; }
    public DateTime? UpdatedAt { get; init; }
}
