using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using TaskManagement.API.Models.Enums;

namespace TaskManagement.API.DTOs.Tasks;

public sealed class UpdateTaskRequestDto
{
    [Required]
    [StringLength(200, MinimumLength = 1)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? Description { get; set; }

    [JsonRequired]
    [EnumDataType(typeof(TaskItemStatus))]
    public required TaskItemStatus Status { get; set; }

    [JsonRequired]
    [EnumDataType(typeof(TaskPriority))]
    public required TaskPriority Priority { get; set; }

    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string Category { get; set; } = string.Empty;

    public DateTime? DueDate { get; set; }

    [Range(1, int.MaxValue)]
    public int? AssignedToUserId { get; set; }
}
