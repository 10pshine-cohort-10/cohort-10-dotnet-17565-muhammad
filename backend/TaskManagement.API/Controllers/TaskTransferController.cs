using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagement.API.DTOs.Tasks;
using TaskManagement.API.Extensions;
using TaskManagement.API.Models.Enums;
using TaskManagement.API.Services.Interfaces;

namespace TaskManagement.API.Controllers;

[ApiController]
[Route("api/tasks")]
[Authorize]
public sealed class TaskTransferController : ControllerBase
{
    private readonly ITaskTransferService _taskTransferService;

    public TaskTransferController(ITaskTransferService taskTransferService)
    {
        ArgumentNullException.ThrowIfNull(taskTransferService);
        _taskTransferService = taskTransferService;
    }

    [HttpGet("export")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public Task<IActionResult> ExportAsync(
        [FromQuery] TaskFilterQueryDto filter,
        [FromQuery] string format = "csv",
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filter);
        return ExportInternalAsync(format, filter, cancellationToken);
    }

    [HttpPost("import")]
    [RequestSizeLimit(2_097_152)]
    [ProducesResponseType(typeof(TaskImportResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TaskImportResultDto>> ImportAsync(
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            return BadRequest(new { message = "Please select a non-empty .csv or .json file." });
        }

        var userId = User.GetRequiredUserId();
        var isAdmin = User.IsInRole(nameof(UserRole.Admin));

        await using var stream = file.OpenReadStream();
        var result = await _taskTransferService.ImportAsync(
            stream,
            file.FileName,
            file.Length,
            userId,
            isAdmin,
            cancellationToken);

        return Ok(result);
    }

    private async Task<IActionResult> ExportInternalAsync(
        string format,
        TaskFilterQueryDto filter,
        CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        var isAdmin = User.IsInRole(nameof(UserRole.Admin));
        var export = await _taskTransferService.ExportAsync(format, filter, userId, isAdmin, cancellationToken);
        return File(export.Content, export.ContentType, export.FileName);
    }
}
