using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntentOps.App.Services;
using IntentOps.App.Views.Dialogs;

namespace IntentOps.App.ViewModels;

public partial class IntentEditorDialogViewModel : ObservableObject
{
    private readonly IDialogService dialogService;

    public IntentEditorDialogViewModel(IDialogService dialogService)
    {
        this.dialogService = dialogService;
    }

    public event EventHandler<bool?>? CloseRequested;

    public IntentEditorDialogResult? Result { get; private set; }

    [ObservableProperty]
    private string id = string.Empty;

    [ObservableProperty]
    private string name = string.Empty;

    [ObservableProperty]
    private string description = string.Empty;

    [ObservableProperty]
    private string exampleDraft = string.Empty;

    [ObservableProperty]
    private string? errorMessage;

    public ObservableCollection<string> Examples { get; } = new();

    public void Load(IntentEditViewModel? source)
    {
        Result = null;
        ErrorMessage = null;
        Id = source?.Id ?? string.Empty;
        Name = source?.Name ?? string.Empty;
        Description = source?.Description ?? string.Empty;
        ExampleDraft = string.Empty;
        Examples.Clear();

        if (source is null)
        {
            return;
        }

        foreach (string example in source.Examples)
        {
            Examples.Add(example);
        }
    }

    [RelayCommand]
    private void AddExample()
    {
        CommitExampleDraft();
    }

    [RelayCommand]
    private void RemoveExample(string? example)
    {
        if (example is null)
        {
            return;
        }

        if (!dialogService.Confirm("Remove example", "Do you want to remove this example?"))
        {
            return;
        }

        Examples.Remove(example);
    }

    [RelayCommand]
    private void Save()
    {
        ErrorMessage = null;
        CommitExampleDraft();
        string normalizedId = NormalizeId(Id);

        if (string.IsNullOrWhiteSpace(normalizedId))
        {
            ErrorMessage = "Intent id is required.";
            return;
        }

        if (string.IsNullOrWhiteSpace(Name))
        {
            ErrorMessage = "Intent name is required.";
            return;
        }

        Result = new IntentEditorDialogResult
        {
            Id = normalizedId,
            Name = Name.Trim(),
            Description = string.IsNullOrWhiteSpace(Description) ? null : Description.Trim(),
            Examples = Examples
                .Where(example => !string.IsNullOrWhiteSpace(example))
                .Select(example => example.Trim())
                .Distinct(StringComparer.Ordinal)
                .ToArray()
        };

        CloseRequested?.Invoke(this, true);
    }

    [RelayCommand]
    private void Cancel()
    {
        CloseRequested?.Invoke(this, false);
    }

    private void CommitExampleDraft()
    {
        if (string.IsNullOrWhiteSpace(ExampleDraft))
        {
            return;
        }

        string normalized = ExampleDraft.Trim();
        if (!Examples.Any(example => string.Equals(example.Trim(), normalized, StringComparison.Ordinal)))
        {
            Examples.Add(normalized);
        }

        ExampleDraft = string.Empty;
    }

    private static string NormalizeId(string value)
    {
        string normalized = value.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        StringBuilder builder = new();
        bool previousWasSeparator = false;

        foreach (char character in normalized)
        {
            UnicodeCategory category = CharUnicodeInfo.GetUnicodeCategory(character);
            if (category == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsLetterOrDigit(character))
            {
                builder.Append(character);
                previousWasSeparator = false;
                continue;
            }

            if (char.IsWhiteSpace(character) || character == '-' || character == '_')
            {
                if (!previousWasSeparator && builder.Length > 0)
                {
                    builder.Append('_');
                    previousWasSeparator = true;
                }
            }
        }

        return builder.ToString().Trim('_');
    }
}
