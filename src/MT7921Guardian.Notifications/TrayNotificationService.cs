using Microsoft.Extensions.Logging;
using MT7921Guardian.Shared;

namespace MT7921Guardian.Notifications;

public sealed class TrayNotificationService(ILogger<TrayNotificationService> logger) : INotificationService
{
    public event EventHandler<(string Title, string Message)>? NotificationRequested;
    public void Show(string title, string message)
    {
        logger.LogInformation("Notification: {Title}: {Message}", title, message);
        NotificationRequested?.Invoke(this, (title, message));
    }
}
