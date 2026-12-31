namespace TaskManagement.API.DTOs.Tasks;

public sealed class TaskImportResultDto
{
    public int ImportedCount { get; init; }
    public int FailedCount { get; init; }
    public IReadOnlyList<string> Errors { get; init; } = [];
}
