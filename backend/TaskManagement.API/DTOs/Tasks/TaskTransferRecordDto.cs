namespace TaskManagement.API.DTOs.Tasks;

public sealed class TaskTransferRecordDto
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Status { get; set; }
    public string? Priority { get; set; }
    public string? Category { get; set; }
    public string? DueDate { get; set; }
}
