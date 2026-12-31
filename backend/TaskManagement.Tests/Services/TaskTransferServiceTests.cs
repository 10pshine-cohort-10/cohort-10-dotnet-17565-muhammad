using System.Text;
using Microsoft.Extensions.Logging;
using Moq;
using TaskManagement.API.DTOs.Tasks;
using TaskManagement.API.Exceptions;
using TaskManagement.API.Models;
using TaskManagement.API.Models.Enums;
using TaskManagement.API.Repositories.Interfaces;
using TaskManagement.API.Services;
using TaskManagement.API.Services.Interfaces;

namespace TaskManagement.Tests.Services;

public sealed class TaskTransferServiceTests
{
    private readonly Mock<ITaskRepository> _taskRepositoryMock = new();
    private readonly Mock<ITaskService> _taskServiceMock = new();
    private readonly Mock<ILogger<TaskTransferService>> _loggerMock = new();

    private TaskTransferService CreateSut() =>
        new(_taskRepositoryMock.Object, _taskServiceMock.Object, _loggerMock.Object);

    [Fact]
    public async Task ExportAsync_Csv_NeutralizesFormulaInjectionAndEscapesQuotes()
    {
        var tasks = new List<TaskItem>
        {
            new()
            {
                Id = 1,
                Title = "=SUM(A1:A2)",
                Description = "Contains, comma and \"quotes\"",
                Status = TaskItemStatus.InProgress,
                Priority = TaskPriority.High,
                Category = "Security",
                DueDate = new DateTime(2027, 3, 15, 0, 0, 0, DateTimeKind.Utc)
            }
        };

        _taskRepositoryMock
            .Setup(r => r.GetAllAsync(It.IsAny<TaskFilterQueryDto>(), 5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(tasks);

        var export = await CreateSut().ExportAsync("csv", new TaskFilterQueryDto(), currentUserId: 5, isAdmin: false, CancellationToken.None);

        var csv = Encoding.UTF8.GetString(export.Content);
        Assert.Equal("text/csv; charset=utf-8", export.ContentType);
        Assert.EndsWith(".csv", export.FileName);
        Assert.Contains("'=SUM(A1:A2)", csv);
        Assert.Contains("\"Contains, comma and \"\"quotes\"\"\"", csv);
    }

    [Fact]
    public async Task ExportAsync_Json_ReturnsSerializedRecords()
    {
        var tasks = new List<TaskItem>
        {
            new()
            {
                Id = 2,
                Title = "Prepare report",
                Status = TaskItemStatus.Completed,
                Priority = TaskPriority.Low,
                Category = "Ops"
            }
        };

        _taskRepositoryMock
            .Setup(r => r.GetAllAsync(It.IsAny<TaskFilterQueryDto>(), null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(tasks);

        var export = await CreateSut().ExportAsync("json", new TaskFilterQueryDto(), currentUserId: 1, isAdmin: true, CancellationToken.None);

        var json = Encoding.UTF8.GetString(export.Content);
        Assert.Equal("application/json", export.ContentType);
        Assert.Contains("Prepare report", json);
        Assert.Contains("Completed", json);
    }

    [Fact]
    public async Task ExportAsync_WithUnsupportedFormat_ThrowsBadRequestException()
    {
        await Assert.ThrowsAsync<BadRequestException>(() =>
            CreateSut().ExportAsync("xml", new TaskFilterQueryDto(), currentUserId: 1, isAdmin: false, CancellationToken.None));
    }

    [Fact]
    public async Task ImportAsync_CsvWithMixedValidAndInvalidRows_ImportsValidAndReportsErrors()
    {
        const string csv = "Title,Description,Status,Priority,Category,DueDate\r\n" +
                           "\"Ship v1, phase 1\",Details,Pending,High,Release,2027-05-01\r\n" +
                           "Broken Row,Desc,InvalidStatus,Medium,Ops,2027-05-02\r\n";

        _taskServiceMock
            .Setup(s => s.CreateAsync(It.IsAny<CreateTaskRequestDto>(), 7, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TaskDto { Id = 10, Title = "Ship v1, phase 1" });

        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(csv));
        var result = await CreateSut().ImportAsync(stream, "tasks.csv", stream.Length, currentUserId: 7, isAdmin: false, CancellationToken.None);

        Assert.Equal(1, result.ImportedCount);
        Assert.Equal(1, result.FailedCount);
        Assert.Single(result.Errors);
        Assert.Contains("Invalid status", result.Errors[0]);
    }

    [Fact]
    public async Task ImportAsync_Json_ImportsAllValidTasks()
    {
        const string json = """
        [
          { "title": "Task A", "status": "Pending", "priority": "Low", "category": "Backend" },
          { "title": "Task B", "status": "Completed", "priority": "Critical", "category": "QA" }
        ]
        """;

        _taskServiceMock
            .Setup(s => s.CreateAsync(It.IsAny<CreateTaskRequestDto>(), 3, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TaskDto { Id = 1 });

        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
        var result = await CreateSut().ImportAsync(stream, "backup.json", stream.Length, currentUserId: 3, isAdmin: true, CancellationToken.None);

        Assert.Equal(2, result.ImportedCount);
        Assert.Equal(0, result.FailedCount);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public async Task ImportAsync_WithOversizedOrUnsupportedFile_ThrowsBadRequestException()
    {
        await using var stream = new MemoryStream("abc"u8.ToArray());

        await Assert.ThrowsAsync<BadRequestException>(() =>
            CreateSut().ImportAsync(stream, "tasks.csv", TaskTransferService.MaxImportFileBytes + 1, 1, false, CancellationToken.None));

        await Assert.ThrowsAsync<BadRequestException>(() =>
            CreateSut().ImportAsync(stream, "malware.exe", stream.Length, 1, false, CancellationToken.None));
    }
}
