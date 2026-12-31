using TaskManagement.API.DTOs.Tasks;

namespace TaskManagement.API.Services.Interfaces;

public sealed record TaskExportFile(byte[] Content, string ContentType, string FileName);

public interface ITaskTransferService
{
    Task<TaskExportFile> ExportAsync(
        string format,
        TaskFilterQueryDto filter,
        int currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<TaskImportResultDto> ImportAsync(
        Stream fileStream,
        string fileName,
        long fileLength,
        int currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);
}
