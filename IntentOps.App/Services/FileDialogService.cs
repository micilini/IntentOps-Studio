using System.IO;
using Microsoft.Win32;

namespace IntentOps.App.Services;

public sealed class FileDialogService : IFileDialogService
{
    public string? PickProjectFile(string initialDirectory)
    {
        OpenFileDialog dialog = new()
        {
            Title = "Open IntentOps project",
            Filter = "IntentOps project (project.json)|project.json|JSON files (*.json)|*.json|All files (*.*)|*.*",
            CheckFileExists = true,
            Multiselect = false
        };

        if (Directory.Exists(initialDirectory))
        {
            dialog.InitialDirectory = initialDirectory;
        }

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? PickBusinessProfileFile(string initialDirectory)
    {
        OpenFileDialog dialog = new()
        {
            Title = "Import business profile",
            Filter = "IntentOps business profile (*.json)|*.json|JSON files (*.json)|*.json|All files (*.*)|*.*",
            CheckFileExists = true,
            Multiselect = false
        };

        if (Directory.Exists(initialDirectory))
        {
            dialog.InitialDirectory = initialDirectory;
        }

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? PickBusinessProfileExportPath(string initialDirectory, string suggestedFileName)
    {
        SaveFileDialog dialog = new()
        {
            Title = "Export business profile",
            Filter = "IntentOps business profile (*.json)|*.json|JSON files (*.json)|*.json|All files (*.*)|*.*",
            FileName = suggestedFileName,
            AddExtension = true,
            DefaultExt = ".json"
        };

        if (Directory.Exists(initialDirectory))
        {
            dialog.InitialDirectory = initialDirectory;
        }

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? OpenConversationImportFile()
    {
        OpenFileDialog dialog = new()
        {
            Title = "Import conversations",
            Filter = "Conversation files (*.json;*.csv)|*.json;*.csv|JSON files (*.json)|*.json|CSV files (*.csv)|*.csv|All files (*.*)|*.*",
            CheckFileExists = true,
            Multiselect = false
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? PickDatasetExportPath(string extension, string suggestedFileName)
    {
        string normalized = extension.StartsWith(".", StringComparison.Ordinal) ? extension : $".{extension}";
        SaveFileDialog dialog = new()
        {
            Title = "Export dataset",
            Filter = FilterForExtension(normalized),
            FileName = suggestedFileName,
            AddExtension = true,
            DefaultExt = normalized
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? PickDatasetPackageExportPath(string suggestedFileName)
    {
        SaveFileDialog dialog = new()
        {
            Title = "Export dataset package",
            Filter = "IntentOps dataset package (*.intentops-dataset.zip)|*.intentops-dataset.zip|ZIP files (*.zip)|*.zip|All files (*.*)|*.*",
            FileName = suggestedFileName,
            AddExtension = true,
            DefaultExt = ".zip",
            OverwritePrompt = true
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? OpenDatasetPackageFile()
    {
        OpenFileDialog dialog = new()
        {
            Title = "Import dataset package",
            Filter = "IntentOps dataset package (*.intentops-dataset.zip;*.zip)|*.intentops-dataset.zip;*.zip|ZIP files (*.zip)|*.zip|All files (*.*)|*.*",
            CheckFileExists = true,
            Multiselect = false
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? PickModelExportPath(string suggestedFileName)
    {
        SaveFileDialog dialog = new()
        {
            Title = "Export trained model",
            Filter = "IntentOps trained model package (*.intentops-model.zip)|*.intentops-model.zip|ZIP files (*.zip)|*.zip|All files (*.*)|*.*",
            FileName = suggestedFileName,
            AddExtension = true,
            DefaultExt = ".zip",
            OverwritePrompt = true
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? OpenModelPackageFile()
    {
        OpenFileDialog dialog = new()
        {
            Title = "Import trained model package",
            Filter = "IntentOps trained model package (*.intentops-model.zip;*.zip)|*.intentops-model.zip;*.zip|ZIP files (*.zip)|*.zip|All files (*.*)|*.*",
            CheckFileExists = true,
            Multiselect = false
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? PickRecommendationsExportPath(string suggestedFileName)
    {
        SaveFileDialog dialog = new()
        {
            Title = "Export recommendations JSON",
            Filter = "IntentOps recommendations JSON (*.json)|*.json|JSON files (*.json)|*.json|All files (*.*)|*.*",
            FileName = suggestedFileName,
            AddExtension = true,
            DefaultExt = ".json",
            OverwritePrompt = true
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? PickGapsExportPath(string suggestedFileName)
    {
        SaveFileDialog dialog = new()
        {
            Title = "Export gaps JSON",
            Filter = "IntentOps gaps JSON (*.json)|*.json|JSON files (*.json)|*.json|All files (*.*)|*.*",
            FileName = suggestedFileName,
            AddExtension = true,
            DefaultExt = ".json",
            OverwritePrompt = true
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? PickProjectBackupExportPath(string suggestedFileName)
    {
        SaveFileDialog dialog = new()
        {
            Title = "Export full project backup",
            Filter = "IntentOps project backup (*.intentops-backup.zip)|*.intentops-backup.zip|ZIP files (*.zip)|*.zip|All files (*.*)|*.*",
            FileName = suggestedFileName,
            AddExtension = true,
            DefaultExt = ".zip",
            OverwritePrompt = true
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? OpenProjectBackupFile()
    {
        OpenFileDialog dialog = new()
        {
            Title = "Restore project backup",
            Filter = "IntentOps project backup (*.intentops-backup.zip;*.zip)|*.intentops-backup.zip;*.zip|ZIP files (*.zip)|*.zip|All files (*.*)|*.*",
            CheckFileExists = true,
            Multiselect = false
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    private static string FilterForExtension(string extension)
    {
        return extension.ToLowerInvariant() switch
        {
            ".json" => "IntentOps dataset JSON (*.json)|*.json|JSON files (*.json)|*.json|All files (*.*)|*.*",
            ".jsonl" => "JSON Lines (*.jsonl)|*.jsonl|All files (*.*)|*.*",
            ".csv" => "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
            _ => "All files (*.*)|*.*"
        };
    }
}
