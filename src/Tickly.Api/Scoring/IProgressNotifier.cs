using Microsoft.AspNetCore.SignalR;
using Tickly.Api.Realtime;

namespace Tickly.Api.Scoring;

public interface IProgressNotifier
{
    Task ProgressChangedAsync(
        Guid userId, int points, int level, int difference,
        CancellationToken cancellationToken = default);
}

internal sealed class SignalRProgressNotifier(
    IHubContext<ProgressNotificationsHub> hubContext,
    ILogger<SignalRProgressNotifier> logger) : IProgressNotifier
{
    public async Task ProgressChangedAsync(
        Guid userId, int points, int level, int difference,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await hubContext.Clients
                .User(userId.ToString())
                .SendAsync(
                    ProgressNotificationEvents.ProgressChanged,
                    new ProgressChangedMessage(points, level, difference),
                    cancellationToken);
        }
        catch (Exception ex)
        {
            // A failed push must never undo or fail an already committed score change
            logger.LogWarning(ex, "Failed to push progress.changed to user {UserId}", userId);
        }
    }
}