using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagement.API.DTOs.Tasks;
using TaskManagement.API.Extensions;
using TaskManagement.API.Models.Enums;
using TaskManagement.API.Services.Interfaces;

namespace TaskManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class TasksController : ControllerBase
{
    private readonly ITaskService _taskService;

    public TasksController(ITaskService taskService)
    {
        ArgumentNullException.ThrowIfNull(taskService);
        _taskService = taskService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<TaskDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public Task<ActionResult<IReadOnlyList<TaskDto>>> GetTasksAsync(
        [FromQuery] TaskFilterQueryDto filter,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(filter);
        return GetTasksInternalAsync(filter, cancellationToken);
    }

    [HttpGet("summary")]
    [ProducesResponseType(typeof(TaskSummaryDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<TaskSummaryDto>> GetSummaryAsync(CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        var isAdmin = User.IsInRole(nameof(UserRole.Admin));
        var summary = await _taskService.GetSummaryAsync(userId, isAdmin, cancellationToken);
        return Ok(summary);
    }

    [HttpGet("{id:int}", Name = "GetTaskById")]
    [ProducesResponseType(typeof(TaskDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskDto>> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        var isAdmin = User.IsInRole(nameof(UserRole.Admin));
        var task = await _taskService.GetByIdAsync(id, userId, isAdmin, cancellationToken);
        return Ok(task);
    }

    [HttpPost]
    [ProducesResponseType(typeof(TaskDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public Task<ActionResult<TaskDto>> CreateAsync(
        [FromBody] CreateTaskRequestDto request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        return CreateInternalAsync(request, cancellationToken);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(TaskDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<ActionResult<TaskDto>> UpdateAsync(
        int id,
        [FromBody] UpdateTaskRequestDto request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        return UpdateInternalAsync(id, request, cancellationToken);
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        var isAdmin = User.IsInRole(nameof(UserRole.Admin));
        await _taskService.DeleteAsync(id, userId, isAdmin, cancellationToken);
        return NoContent();
    }

    private async Task<ActionResult<IReadOnlyList<TaskDto>>> GetTasksInternalAsync(
        TaskFilterQueryDto filter,
        CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        var isAdmin = User.IsInRole(nameof(UserRole.Admin));
        var tasks = await _taskService.GetTasksAsync(filter, userId, isAdmin, cancellationToken);
        return Ok(tasks);
    }

    private async Task<ActionResult<TaskDto>> CreateInternalAsync(
        CreateTaskRequestDto request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        var isAdmin = User.IsInRole(nameof(UserRole.Admin));
        var created = await _taskService.CreateAsync(request, userId, isAdmin, cancellationToken);
        return CreatedAtRoute("GetTaskById", new { id = created.Id }, created);
    }

    private async Task<ActionResult<TaskDto>> UpdateInternalAsync(
        int id,
        UpdateTaskRequestDto request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        var isAdmin = User.IsInRole(nameof(UserRole.Admin));
        var updated = await _taskService.UpdateAsync(id, request, userId, isAdmin, cancellationToken);
        return Ok(updated);
    }
}
