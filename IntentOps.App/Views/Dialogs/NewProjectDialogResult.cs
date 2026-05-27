namespace IntentOps.App.Views.Dialogs;

public sealed class NewProjectDialogResult
{
    public required string Name { get; init; }
    public string? Description { get; init; }
    public required string Language { get; init; }
    public string? Industry { get; init; }
    public bool EncryptDatabase { get; init; }
    public string? DatabasePassword { get; init; }
}
