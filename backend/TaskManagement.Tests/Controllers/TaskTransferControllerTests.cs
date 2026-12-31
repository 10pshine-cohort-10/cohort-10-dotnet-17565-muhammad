using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using TaskManagement.API.Controllers;
using TaskManagement.API.DTOs.Tasks;
using TaskManagement.API.Services.Interfaces;

namespace TaskManagement.Tests.Controllers;

public sealed class TaskTransferControllerTests
{
    private readonly Mock<ITaskTransferService> _transferServiceMock = new();

    private TaskTransferController CreateController(string userId, string role)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId),
            new Claim(ClaimTypes.Role, role)
        };

        return new TaskTransferController(_transferServiceMock.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Bearer"))
                }
            }
        };
    }

    [Fact]
    public async Task ExportAsync_ReturnsFileContentResult()
    {
        var payload = "Title,Status\nDemo,Pending\n"u8.ToArray();
        _transferServiceMock
            .Setup(s => s.ExportAsync("csv", It.IsAny<TaskFilterQueryDto>(), 4, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TaskExportFile(payload, "text/csv; charset=utf-8", "tasks.csv"));

        var result = await CreateController("4", "User").ExportAsync(new TaskFilterQueryDto(), "csv", CancellationToken.None);

        var fileResult = Assert.IsType<FileContentResult>(result);
        Assert.Equal("text/csv; charset=utf-8", fileResult.ContentType);
        Assert.Equal("tasks.csv", fileResult.FileDownloadName);
        Assert.Equal(payload, fileResult.FileContents);
    }

    [Fact]
    public async Task ImportAsync_WhenFileMissing_ReturnsBadRequest()
    {
        var result = await CreateController("4", "User").ImportAsync(null, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result.Result);
    }

    [Fact]
    public async Task ImportAsync_WithValidFile_DelegatesAndReturnsOk()
    {
        var bytes = Encoding.UTF8.GetBytes("Title\nImported Task\n");
        await using var stream = new MemoryStream(bytes);
        var formFile = new FormFile(stream, 0, bytes.Length, "file", "tasks.csv");

        var expected = new TaskImportResultDto { ImportedCount = 1, FailedCount = 0, Errors = [] };
        _transferServiceMock
            .Setup(s => s.ImportAsync(It.IsAny<Stream>(), "tasks.csv", bytes.Length, 1, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        var result = await CreateController("1", "Admin").ImportAsync(formFile, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(expected, ok.Value);
    }
}
