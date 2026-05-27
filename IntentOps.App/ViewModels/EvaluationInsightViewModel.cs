using CommunityToolkit.Mvvm.ComponentModel;

namespace IntentOps.App.ViewModels;

public sealed class EvaluationInsightViewModel : ObservableObject
{
    public EvaluationInsightViewModel(string message)
    {
        Message = message;
        Kind = message.Contains("strong", StringComparison.OrdinalIgnoreCase)
            ? "Good"
            : message.Contains("attention", StringComparison.OrdinalIgnoreCase) || message.Contains("low", StringComparison.OrdinalIgnoreCase) || message.Contains("Confusion", StringComparison.OrdinalIgnoreCase)
                ? "Warning"
                : "Info";

        Title = Kind switch
        {
            "Good" => "Strong signal",
            "Warning" => "Needs attention",
            _ => "Observation"
        };
    }

    public string Kind { get; }
    public string Title { get; }
    public string Message { get; }
}
