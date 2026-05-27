namespace IntentOps.App.Services;

public interface INotificationService
{
    event EventHandler<string>? MessageChanged;
    string? CurrentMessage { get; }
    void Show(string message);
    void Clear();
}
