namespace IntentOps.App.Services;

public sealed class NotificationService : INotificationService
{
    public event EventHandler<string>? MessageChanged;

    public string? CurrentMessage { get; private set; }

    public void Show(string message)
    {
        CurrentMessage = message;
        MessageChanged?.Invoke(this, message);
    }

    public void Clear()
    {
        CurrentMessage = null;
        MessageChanged?.Invoke(this, string.Empty);
    }
}
