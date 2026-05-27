using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntentOps.App.Navigation;
using IntentOps.App.Services;
using IntentOps.App.Utilities;
using IntentOps.Contracts.Enums;
using IntentOps.Core.Dashboard;
using IntentOps.Core.Importers;
using Microsoft.Extensions.Logging;

namespace IntentOps.App.ViewModels;

public partial class ImportConversationsViewModel : ObservableObject
{
    private readonly INavigationService navigationService;
    private readonly AppSessionState sessionState;
    private readonly IFileDialogService fileDialogService;
    private readonly ImportSourceDetector sourceDetector;
    private readonly ConversationImportPreviewService previewService;
    private readonly ILogger<ImportConversationsViewModel> logger;

    public ImportConversationsViewModel(
        INavigationService navigationService,
        AppSessionState sessionState,
        IFileDialogService fileDialogService,
        ImportSourceDetector sourceDetector,
        ConversationImportPreviewService previewService,
        ILogger<ImportConversationsViewModel> logger)
    {
        this.navigationService = navigationService;
        this.sessionState = sessionState;
        this.fileDialogService = fileDialogService;
        this.sourceDetector = sourceDetector;
        this.previewService = previewService;
        this.logger = logger;
    }

    public string ProjectName => sessionState.CurrentProject?.Name ?? "Current project";
    public ObservableCollection<string> Warnings { get; } = new();
    public ObservableCollection<ImportPreviewMessageViewModel> PreviewMessages { get; } = new();
    public bool HasSelectedFile => !string.IsNullOrWhiteSpace(SelectedFilePath);
    public bool HasPreview => MessageCount > 0 || ConversationCount > 0;
    public bool CanGoBack => CurrentStepIndex > 0;
    public bool CanGoNext => CurrentStepIndex < 2 && (CurrentStepIndex == 0 ? HasSelectedFile : HasPreview);
    public bool CanStartImport => HasPreview && !IsBusy && IsBusinessProfileReady();
    public string PreviewDescriptionText
    {
        get
        {
            if (!HasPreview)
            {
                return "Select a valid JSON or CSV file to generate a preview.";
            }

            return $"Showing the first {PreviewMessages.Count} messages from this file. This table is only a preview and does not load every conversation into the grid.";
        }
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelectedFile))]
    [NotifyPropertyChangedFor(nameof(CanGoNext))]
    private string? selectedFilePath;

    [ObservableProperty]
    private string selectedFileName = "No file selected";

    [ObservableProperty]
    private string detectedFormatText = "Not detected";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanGoBack))]
    [NotifyPropertyChangedFor(nameof(CanGoNext))]
    [NotifyPropertyChangedFor(nameof(CanStartImport))]
    private int currentStepIndex;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPreview))]
    [NotifyPropertyChangedFor(nameof(CanGoNext))]
    [NotifyPropertyChangedFor(nameof(CanStartImport))]
    [NotifyPropertyChangedFor(nameof(PreviewDescriptionText))]
    private int conversationCount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPreview))]
    [NotifyPropertyChangedFor(nameof(CanGoNext))]
    [NotifyPropertyChangedFor(nameof(CanStartImport))]
    [NotifyPropertyChangedFor(nameof(PreviewDescriptionText))]
    private int messageCount;

    [ObservableProperty]
    private string dateRangeText = "-";

    [ObservableProperty]
    private string? errorMessage;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanStartImport))]
    private bool isBusy;

    [ObservableProperty]
    private bool detectIntentsAutomatically = true;

    private ImportSourceFormat? detectedFormat;

    [RelayCommand]
    private async Task ChooseFileAsync()
    {
        string? filePath = fileDialogService.OpenConversationImportFile();
        if (filePath is not null)
        {
            await LoadPreviewAsync(filePath);
        }
    }

    public async Task HandleDroppedFileAsync(string filePath)
    {
        await LoadPreviewAsync(filePath);
    }

    [RelayCommand]
    private void GoBack()
    {
        if (CurrentStepIndex > 0)
        {
            CurrentStepIndex--;
        }
    }

    [RelayCommand]
    private void GoNext()
    {
        if (CanGoNext)
        {
            CurrentStepIndex++;
        }
    }

    [RelayCommand]
    private async Task StartImportAsync()
    {
        if (!IsBusinessProfileReady())
        {
            ErrorMessage = "Complete the Business Profile before importing conversations. Add at least 1 product, 1 intent with an example, 1 glossary term and 1 routing rule.";
            return;
        }

        if (SelectedFilePath is null || detectedFormat is null)
        {
            ErrorMessage = "Select a valid JSON or CSV source file first.";
            return;
        }

        await navigationService.NavigateToAsync<ImportProgressViewModel>(
            new ImportProgressNavigationParameters(
                SelectedFilePath,
                detectedFormat.Value,
                DetectIntentsAutomatically));
    }

    [RelayCommand]
    private void BackToDashboard()
    {
        navigationService.NavigateTo<ProjectDashboardViewModel>();
    }

    [RelayCommand]
    private void ClearSelectedFile()
    {
        SelectedFilePath = null;
        SelectedFileName = "No file selected";
        DetectedFormatText = "Not detected";
        ConversationCount = 0;
        MessageCount = 0;
        DateRangeText = "-";
        ErrorMessage = null;
        CurrentStepIndex = 0;
        detectedFormat = null;
        Warnings.Clear();
        PreviewMessages.Clear();
        OnPropertyChanged(nameof(PreviewDescriptionText));
        OnPropertyChanged(nameof(CanStartImport));
    }

    private async Task LoadPreviewAsync(string filePath)
    {
        try
        {
            IsBusy = true;
            ErrorMessage = null;
            Warnings.Clear();
            PreviewMessages.Clear();

            detectedFormat = sourceDetector.Detect(filePath);
            ImportPreviewResult preview = await previewService.PreviewAsync(filePath, CancellationToken.None);

            SelectedFilePath = preview.FilePath;
            SelectedFileName = Path.GetFileName(preview.FilePath);
            DetectedFormatText = preview.Format == ImportSourceFormat.Json ? "JSON" : "CSV";
            ConversationCount = preview.ConversationCount;
            MessageCount = preview.MessageCount;
            DateRangeText = FormatDateRange(preview.FirstMessageAt, preview.LastMessageAt);
            foreach (string warning in preview.Warnings)
            {
                Warnings.Add(warning);
            }

            foreach (var message in preview.PreviewMessages)
            {
                PreviewMessages.Add(new ImportPreviewMessageViewModel(message));
            }

            CurrentStepIndex = 0;
            OnPropertyChanged(nameof(PreviewDescriptionText));
            OnPropertyChanged(nameof(CanStartImport));
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to load conversation import preview. File: {FileName}.", Path.GetFileName(filePath));
            ErrorMessage = UserFacingExceptionMessage.From(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool IsBusinessProfileReady()
    {
        return BusinessProfileReadiness.From(sessionState.CurrentBusinessProfile).IsReady;
    }

    private static string FormatDateRange(DateTimeOffset? first, DateTimeOffset? last)
    {
        if (first is null || last is null)
        {
            return "-";
        }

        return $"{first.Value.ToLocalTime().ToString("g", CultureInfo.CurrentCulture)} - {last.Value.ToLocalTime().ToString("g", CultureInfo.CurrentCulture)}";
    }
}
