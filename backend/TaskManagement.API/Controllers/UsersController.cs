using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagement.API.DTOs.Users;
using TaskManagement.API.Extensions;
using TaskManagement.API.Models.Enums;
using TaskManagement.API.Services.Interfaces;

namespace TaskManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        ArgumentNullException.ThrowIfNull(userService);
        _userService = userService;
    }

    [HttpGet("me")]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserDto>> GetMeAsync(CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        var user = await _userService.GetByIdAsync(userId, cancellationToken);
        return Ok(user);
    }

    [HttpGet]
    [Authorize(Roles = nameof(UserRole.Admin))]
    [ProducesResponseType(typeof(IReadOnlyList<UserDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<UserDto>>> GetAllUsersAsync(CancellationToken cancellationToken)
    {
        var users = await _userService.GetAllAsync(cancellationToken);
        return Ok(users);
    }

    [HttpPatch("{id:int}/role")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<ActionResult<UserDto>> UpdateUserRoleAsync(
        int id,
        [FromBody] UpdateUserRoleDto request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        return UpdateUserRoleInternalAsync(id, request, cancellationToken);
    }

    private async Task<ActionResult<UserDto>> UpdateUserRoleInternalAsync(
        int id,
        UpdateUserRoleDto request,
        CancellationToken cancellationToken)
    {
        var actingAdminId = User.GetRequiredUserId();
        var updatedUser = await _userService.UpdateRoleAsync(id, request.Role, actingAdminId, cancellationToken);
        return Ok(updatedUser);
    }
}
