using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntentOps.Contracts.Models;
using IntentOps.App.Views.Dialogs;

namespace IntentOps.App.ViewModels;

public partial class IntentEditViewModel : ObservableObject
{
    public IntentEditViewModel()
    {
    }

    public IntentEditViewModel(IntentDefinition intent)
    {
        Id = intent.Id;
        Name = intent.Name;
        Description = intent.Description ?? string.Empty;

        foreach (string example in intent.Examples)
        {
            Examples.Add(example);
        }
    }

    [ObservableProperty]
    private string id = string.Empty;

    [ObservableProperty]
    private string name = string.Empty;

    [ObservableProperty]
    private string description = string.Empty;

    [ObservableProperty]
    private string exampleDraft = string.Empty;

    public ObservableCollection<string> Examples { get; } = new();

    public int ExampleCount => Examples.Count;

    [RelayCommand]
    private void AddExample()
    {
        if (string.IsNullOrWhiteSpace(ExampleDraft))
        {
            return;
        }

        Examples.Add(ExampleDraft.Trim());
        ExampleDraft = string.Empty;
        OnPropertyChanged(nameof(ExampleCount));
    }

    [RelayCommand]
    private void RemoveExample(string? example)
    {
        if (example is null)
        {
            return;
        }

        Examples.Remove(example);
        OnPropertyChanged(nameof(ExampleCount));
    }

    public void Apply(IntentEditorDialogResult result)
    {
        Id = result.Id;
        Name = result.Name;
        Description = result.Description ?? string.Empty;
        Examples.Clear();

        foreach (string example in result.Examples)
        {
            Examples.Add(example);
        }

        OnPropertyChanged(nameof(ExampleCount));
    }

    public IntentDefinition ToModel()
    {
        return new IntentDefinition
        {
            Id = Id.Trim(),
            Name = Name.Trim(),
            Description = string.IsNullOrWhiteSpace(Description) ? null : Description.Trim(),
            Examples = Examples
                .Where(example => !string.IsNullOrWhiteSpace(example))
                .Select(example => example.Trim())
                .Distinct(StringComparer.Ordinal)
                .ToArray()
        };
    }
}
