using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using TaskManagement.API.Models.Enums;

namespace TaskManagement.API.DTOs.Users;

public sealed class UpdateUserRoleDto
{
    [JsonRequired]
    [EnumDataType(typeof(UserRole))]
    public required UserRole Role { get; set; }
}
