namespace IntentOps.App.Views.Dialogs;

public sealed class IntentEditorDialogResult
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public string? Description { get; init; }
    public IReadOnlyList<string> Examples { get; init; } = Array.Empty<string>();
}
