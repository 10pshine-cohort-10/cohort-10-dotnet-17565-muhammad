using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using TaskManagement.API.Extensions;
using TaskManagement.API.Models.Enums;

namespace TaskManagement.API.Hubs;

[Authorize]
public sealed class TaskHub : Hub
{
    public const string Route = "/hubs/tasks";
    public const string AdminsGroup = "role:admin";

    private readonly ILogger<TaskHub> _logger;

    public TaskHub(ILogger<TaskHub> logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        _logger = logger;
    }

    public static string UserGroup(int userId) => $"user:{userId}";

    public override async Task OnConnectedAsync()
    {
        if (Context.User is not null)
        {
            var userId = Context.User.GetRequiredUserId();
            await Groups.AddToGroupAsync(Context.ConnectionId, UserGroup(userId), Context.ConnectionAborted);

            if (Context.User.IsInRole(nameof(UserRole.Admin)))
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, AdminsGroup, Context.ConnectionAborted);
            }

            _logger.LogInformation(
                "SignalR client {ConnectionId} connected for user {UserId}.",
                Context.ConnectionId,
                userId);
        }

        await base.OnConnectedAsync();
    }
}
