using TaskManagement.API.Models.Enums;

namespace TaskManagement.API.DTOs.Users;

public sealed class UserDto
{
    public int Id { get; init; }
    public string FullName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public UserRole Role { get; init; }
    public DateTime CreatedAt { get; init; }
}
