namespace TaskManagement.API.DTOs.Tasks;

public sealed class TaskSummaryDto
{
    public int PendingCount { get; init; }
    public int InProgressCount { get; init; }
    public int CompletedCount { get; init; }
    public int TotalCount { get; init; }
}
