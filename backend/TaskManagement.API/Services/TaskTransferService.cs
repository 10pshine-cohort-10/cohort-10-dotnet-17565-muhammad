using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using TaskManagement.API.DTOs.Tasks;
using TaskManagement.API.Exceptions;
using TaskManagement.API.Models;
using TaskManagement.API.Models.Enums;
using TaskManagement.API.Repositories.Interfaces;
using TaskManagement.API.Services.Interfaces;

namespace TaskManagement.API.Services;

public sealed class TaskTransferService : ITaskTransferService
{
    public const long MaxImportFileBytes = 2 * 1024 * 1024;
    public const int MaxImportRows = 500;

    private static readonly char[] FormulaTriggerChars = ['=', '+', '-', '@', '\t', '\r'];

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly ITaskRepository _taskRepository;
    private readonly ITaskService _taskService;
    private readonly ILogger<TaskTransferService> _logger;

    public TaskTransferService(
        ITaskRepository taskRepository,
        ITaskService taskService,
        ILogger<TaskTransferService> logger)
    {
        ArgumentNullException.ThrowIfNull(taskRepository);
        ArgumentNullException.ThrowIfNull(taskService);
        ArgumentNullException.ThrowIfNull(logger);

        _taskRepository = taskRepository;
        _taskService = taskService;
        _logger = logger;
    }

    public Task<TaskExportFile> ExportAsync(
        string format,
        TaskFilterQueryDto filter,
        int currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(format);
        ArgumentNullException.ThrowIfNull(filter);

        var normalizedFormat = format.Trim().ToLowerInvariant();
        if (normalizedFormat is not ("csv" or "json"))
        {
            throw new BadRequestException("Export format must be 'csv' or 'json'.");
        }

        return ExportInternalAsync(normalizedFormat, filter, currentUserId, isAdmin, cancellationToken);
    }

    public Task<TaskImportResultDto> ImportAsync(
        Stream fileStream,
        string fileName,
        long fileLength,
        int currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(fileStream);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);

        if (fileLength <= 0)
        {
            throw new BadRequestException("Import file cannot be empty.");
        }

        if (fileLength > MaxImportFileBytes)
        {
            throw new BadRequestException($"Import file exceeds the {MaxImportFileBytes / (1024 * 1024)} MB limit.");
        }

        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (extension is not (".csv" or ".json"))
        {
            throw new BadRequestException("Only .csv and .json import files are supported.");
        }

        return ImportInternalAsync(fileStream, extension, currentUserId, isAdmin, cancellationToken);
    }

    private async Task<TaskExportFile> ExportInternalAsync(
        string normalizedFormat,
        TaskFilterQueryDto filter,
        int currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        int? scopedUserId = isAdmin ? null : currentUserId;
        var tasks = await _taskRepository.GetAllAsync(filter, scopedUserId, cancellationToken);
        var stamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);

        if (normalizedFormat == "json")
        {
            var records = tasks.Select(ToTransferRecord).ToList();
            var jsonBytes = JsonSerializer.SerializeToUtf8Bytes(records, JsonOptions);
            _logger.LogInformation("User {UserId} exported {Count} tasks as JSON.", currentUserId, records.Count);
            return new TaskExportFile(jsonBytes, "application/json", $"tasks-{stamp}.json");
        }

        var csvContent = BuildCsv(tasks);
        var csvBytes = Encoding.UTF8.GetBytes(csvContent);
        _logger.LogInformation("User {UserId} exported {Count} tasks as CSV.", currentUserId, tasks.Count);
        return new TaskExportFile(csvBytes, "text/csv; charset=utf-8", $"tasks-{stamp}.csv");
    }

    private async Task<TaskImportResultDto> ImportInternalAsync(
        Stream fileStream,
        string extension,
        int currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var records = extension == ".json"
            ? await ParseJsonRecordsAsync(fileStream, cancellationToken)
            : await ParseCsvRecordsAsync(fileStream, cancellationToken);

        if (records.Count > MaxImportRows)
        {
            throw new BadRequestException($"Import files cannot contain more than {MaxImportRows} tasks.");
        }

        var importedCount = 0;
        var errors = new List<string>();

        for (var i = 0; i < records.Count; i++)
        {
            var rowNumber = i + 1;
            var (request, error) = ConvertToCreateRequest(records[i], rowNumber);
            if (error is not null || request is null)
            {
                errors.Add(error ?? $"Row {rowNumber}: invalid task data.");
                continue;
            }

            try
            {
                await _taskService.CreateAsync(request, currentUserId, isAdmin, cancellationToken);
                importedCount++;
            }
            catch (AppException ex)
            {
                errors.Add($"Row {rowNumber}: {ex.Message}");
            }
        }

        _logger.LogInformation(
            "User {UserId} completed task import ({Extension}): Imported={ImportedCount}, Failed={FailedCount}.",
            currentUserId,
            extension,
            importedCount,
            errors.Count);

        return new TaskImportResultDto
        {
            ImportedCount = importedCount,
            FailedCount = errors.Count,
            Errors = errors
        };
    }

    private static async Task<List<TaskTransferRecordDto>> ParseJsonRecordsAsync(
        Stream fileStream,
        CancellationToken cancellationToken)
    {
        try
        {
            var records = await JsonSerializer.DeserializeAsync<List<TaskTransferRecordDto>>(
                fileStream,
                JsonOptions,
                cancellationToken);

            return records ?? throw new BadRequestException("JSON import file must contain an array of tasks.");
        }
        catch (JsonException ex)
        {
            throw new BadRequestException($"Invalid JSON format: {ex.Message}");
        }
    }

    private static async Task<List<TaskTransferRecordDto>> ParseCsvRecordsAsync(
        Stream fileStream,
        CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(fileStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        var content = await reader.ReadToEndAsync(cancellationToken);

        var rows = ParseCsvRows(content);
        if (rows.Count == 0)
        {
            return [];
        }

        var headerMap = BuildHeaderMap(rows[0]);
        if (!headerMap.ContainsKey("title"))
        {
            throw new BadRequestException("CSV header must contain a 'Title' column.");
        }

        var records = new List<TaskTransferRecordDto>();
        for (var i = 1; i < rows.Count; i++)
        {
            var row = rows[i];
            if (row.All(string.IsNullOrWhiteSpace))
            {
                continue;
            }

            records.Add(new TaskTransferRecordDto
            {
                Title = ReadColumn(row, headerMap, "title") ?? string.Empty,
                Description = ReadColumn(row, headerMap, "description"),
                Status = ReadColumn(row, headerMap, "status"),
                Priority = ReadColumn(row, headerMap, "priority"),
                Category = ReadColumn(row, headerMap, "category"),
                DueDate = ReadColumn(row, headerMap, "duedate")
            });
        }

        return records;
    }

    private static (CreateTaskRequestDto? Request, string? Error) ConvertToCreateRequest(
        TaskTransferRecordDto record,
        int rowNumber)
    {
        var title = record.Title?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(title) || title.Length > 200)
        {
            return (null, $"Row {rowNumber}: Title is required and must be 200 characters or fewer.");
        }

        if (record.Description is not null && record.Description.Length > 2000)
        {
            return (null, $"Row {rowNumber}: Description must be 2000 characters or fewer.");
        }

        TaskItemStatus? status = null;
        if (!string.IsNullOrWhiteSpace(record.Status))
        {
            if (!Enum.TryParse<TaskItemStatus>(record.Status.Trim(), ignoreCase: true, out var parsedStatus) ||
                !Enum.IsDefined(parsedStatus))
            {
                return (null, $"Row {rowNumber}: Invalid status '{record.Status}'.");
            }
            status = parsedStatus;
        }

        TaskPriority? priority = null;
        if (!string.IsNullOrWhiteSpace(record.Priority))
        {
            if (!Enum.TryParse<TaskPriority>(record.Priority.Trim(), ignoreCase: true, out var parsedPriority) ||
                !Enum.IsDefined(parsedPriority))
            {
                return (null, $"Row {rowNumber}: Invalid priority '{record.Priority}'.");
            }
            priority = parsedPriority;
        }

        if (record.Category is not null && record.Category.Trim().Length > 100)
        {
            return (null, $"Row {rowNumber}: Category must be 100 characters or fewer.");
        }

        DateTime? dueDate = null;
        if (!string.IsNullOrWhiteSpace(record.DueDate))
        {
            if (!DateTime.TryParse(
                record.DueDate.Trim(),
                CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal,
                out var parsedDueDate))
            {
                return (null, $"Row {rowNumber}: Invalid due date '{record.DueDate}'.");
            }
            dueDate = parsedDueDate;
        }

        return (new CreateTaskRequestDto
        {
            Title = title,
            Description = record.Description,
            Status = status,
            Priority = priority,
            Category = record.Category,
            DueDate = dueDate
        }, null);
    }

    private static TaskTransferRecordDto ToTransferRecord(TaskItem task) =>
        new()
        {
            Title = task.Title,
            Description = task.Description,
            Status = task.Status.ToString(),
            Priority = task.Priority.ToString(),
            Category = task.Category,
            DueDate = task.DueDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
        };

    private static string BuildCsv(IReadOnlyList<TaskItem> tasks)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Title,Description,Status,Priority,Category,DueDate");

        foreach (var task in tasks)
        {
            var due = task.DueDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty;
            sb.Append(EscapeCsvField(task.Title)).Append(',');
            sb.Append(EscapeCsvField(task.Description)).Append(',');
            sb.Append(EscapeCsvField(task.Status.ToString())).Append(',');
            sb.Append(EscapeCsvField(task.Priority.ToString())).Append(',');
            sb.Append(EscapeCsvField(task.Category)).Append(',');
            sb.AppendLine(EscapeCsvField(due));
        }

        return sb.ToString();
    }

    private static string EscapeCsvField(string? raw)
    {
        if (string.IsNullOrEmpty(raw))
        {
            return string.Empty;
        }

        var safe = raw.IndexOfAny(FormulaTriggerChars) == 0 ? $"'{raw}" : raw;
        if (safe.Contains(',') || safe.Contains('"') || safe.Contains('\n') || safe.Contains('\r'))
        {
            return $"\"{safe.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
        }

        return safe;
    }

    private static Dictionary<string, int> BuildHeaderMap(IReadOnlyList<string> headers)
    {
        var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < headers.Count; i++)
        {
            var key = headers[i].Trim().TrimStart('\uFEFF');
            if (!string.IsNullOrWhiteSpace(key) && !map.ContainsKey(key))
            {
                map[key] = i;
            }
        }
        return map;
    }

    private static string? ReadColumn(IReadOnlyList<string> row, Dictionary<string, int> headerMap, string column)
    {
        if (!headerMap.TryGetValue(column, out var index) || index >= row.Count)
        {
            return null;
        }
        return row[index];
    }

    private static List<List<string>> ParseCsvRows(string content)
    {
        var rows = new List<List<string>>();
        var currentRow = new List<string>();
        var field = new StringBuilder();
        var inQuotes = false;
        var index = 0;

        while (index < content.Length)
        {
            var ch = content[index];

            if (inQuotes)
            {
                if (ch == '"' && index + 1 < content.Length && content[index + 1] == '"')
                {
                    field.Append('"');
                    index += 2;
                    continue;
                }

                if (ch == '"')
                {
                    inQuotes = false;
                }
                else
                {
                    field.Append(ch);
                }

                index++;
                continue;
            }

            if (ch == '"')
            {
                inQuotes = true;
                index++;
            }
            else if (ch == ',')
            {
                currentRow.Add(field.ToString());
                field.Clear();
                index++;
            }
            else if (ch is '\r' or '\n')
            {
                index += (ch == '\r' && index + 1 < content.Length && content[index + 1] == '\n') ? 2 : 1;
                currentRow.Add(field.ToString());
                field.Clear();
                rows.Add(currentRow);
                currentRow = [];
            }
            else
            {
                field.Append(ch);
                index++;
            }
        }

        if (field.Length > 0 || currentRow.Count > 0)
        {
            currentRow.Add(field.ToString());
            rows.Add(currentRow);
        }

        return rows;
    }
}
