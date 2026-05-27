using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntentOps.App.Navigation;
using IntentOps.App.Services;
using IntentOps.App.Utilities;
using IntentOps.App.Views.Dialogs;
using IntentOps.Contracts.Abstractions;
using IntentOps.Contracts.Enums;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Schemas;
using IntentOps.Core.Persistence;
using Microsoft.Extensions.Logging;

namespace IntentOps.App.ViewModels;

public partial class BusinessProfileViewModel : ObservableObject, IAsyncInitializable, IDisposable
{
    private readonly INavigationService navigationService;
    private readonly AppSessionState sessionState;
    private readonly IBusinessProfileRepository repository;
    private readonly ProjectRepository projectRepository;
    private readonly IFileDialogService fileDialogService;
    private readonly IIntentEditorDialogService intentEditorDialogService;
    private readonly IDialogService dialogService;
    private readonly ILogger<BusinessProfileViewModel> logger;
    private readonly SemaphoreSlim saveSemaphore = new(1, 1);
    private bool isLoading;

    public BusinessProfileViewModel(
        INavigationService navigationService,
        AppSessionState sessionState,
        IBusinessProfileRepository repository,
        ProjectRepository projectRepository,
        IFileDialogService fileDialogService,
        IIntentEditorDialogService intentEditorDialogService,
        IDialogService dialogService,
        ILogger<BusinessProfileViewModel> logger)
    {
        this.navigationService = navigationService;
        this.sessionState = sessionState;
        this.repository = repository;
        this.projectRepository = projectRepository;
        this.fileDialogService = fileDialogService;
        this.intentEditorDialogService = intentEditorDialogService;
        this.dialogService = dialogService;
        this.logger = logger;
        this.navigationService.NavigationRequested += OnNavigationRequested;

        Products.CollectionChanged += (_, _) => OnCollectionChanged();
        Intents.CollectionChanged += (_, _) => OnCollectionChanged();
        Glossary.CollectionChanged += (_, _) => OnCollectionChanged();
        RoutingRules.CollectionChanged += (_, _) => OnCollectionChanged();
    }

    public string ProjectName => sessionState.CurrentProject?.Name ?? "Project";
    public IReadOnlyList<string> AvailableLanguages { get; } = ["pt-BR", "en-US", "es-ES"];
    public IReadOnlyList<RoutingPriority> AvailablePriorities { get; } = Enum.GetValues<RoutingPriority>();
    public ObservableCollection<ProductEditViewModel> Products { get; } = new();
    public ObservableCollection<IntentEditViewModel> Intents { get; } = new();
    public ObservableCollection<GlossaryTermEditViewModel> Glossary { get; } = new();
    public ObservableCollection<RoutingRuleEditViewModel> RoutingRules { get; } = new();
    public bool HasProducts => Products.Count > 0;
    public bool HasIntents => Intents.Count > 0;
    public bool HasGlossary => Glossary.Count > 0;
    public bool HasRoutingRules => RoutingRules.Count > 0;
    public string ModificationStatus => IsModified ? "Modified" : "Saved";
    public bool CanImportConversations =>
        !IsBusy &&
        !string.IsNullOrWhiteSpace(Name) &&
        !string.IsNullOrWhiteSpace(Industry) &&
        !string.IsNullOrWhiteSpace(Description) &&
        !string.IsNullOrWhiteSpace(Language) &&
        Products.Count > 0 &&
        Intents.Count > 0 &&
        Glossary.Count > 0 &&
        RoutingRules.Count > 0;

    [ObservableProperty]
    private string name = string.Empty;

    [ObservableProperty]
    private string industry = string.Empty;

    [ObservableProperty]
    private string language = "pt-BR";

    [ObservableProperty]
    private string description = string.Empty;

    [ObservableProperty]
    private int selectedTabIndex;

    [ObservableProperty]
    private bool isModified;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanImportConversations))]
    private bool isBusy;

    [ObservableProperty]
    private string? statusMessage;

    [ObservableProperty]
    private string? errorMessage;

    public async Task InitializeAsync(NavigationContext context, CancellationToken cancellationToken)
    {
        await LoadAsync();
    }

    [RelayCommand]
    private async Task BackToDashboardAsync()
    {
        bool saved = await AutoSaveBeforeLeavingAsync();
        if (!saved)
        {
            return;
        }

        await navigationService.NavigateToAsync<ProjectDashboardViewModel>();
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        await SaveProfileAsync("Business profile saved.", true, true);
    }

    [RelayCommand]
    private Task DiscardChangesAsync()
    {
        return LoadAsync();
    }

    [RelayCommand]
    private async Task ImportFromFileAsync()
    {
        try
        {
            IsBusy = true;
            ErrorMessage = null;
            StatusMessage = null;
            string initialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            string? filePath = fileDialogService.PickBusinessProfileFile(initialDirectory);

            if (filePath is null)
            {
                return;
            }

            BusinessProfile profile = await repository.ImportFromFileAsync(filePath, CancellationToken.None);
            PopulateFromProfile(profile, true);
            bool saved = await SaveProfileAsync("Business profile imported and applied to this project.", true, true);
            if (!saved)
            {
                return;
            }
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to import business profile for project {ProjectId}.", sessionState.CurrentProjectId);
            ErrorMessage = UserFacingExceptionMessage.From(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ExportToFileAsync()
    {
        try
        {
            IsBusy = true;
            ErrorMessage = null;
            StatusMessage = null;
            BusinessProfile profile = BuildProfile(RequireProjectId());
            string initialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            string suggestedFileName = $"{profile.Business.Id}-business-profile.json";
            string? filePath = fileDialogService.PickBusinessProfileExportPath(initialDirectory, suggestedFileName);

            if (filePath is null)
            {
                return;
            }

            await repository.ExportToFileAsync(profile, filePath, CancellationToken.None);
            StatusMessage = "Business profile exported.";
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to export business profile for project {ProjectId}.", sessionState.CurrentProjectId);
            ErrorMessage = UserFacingExceptionMessage.From(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanImportConversations))]
    private async Task ImportConversationsAsync()
    {
        bool saved = await AutoSaveBeforeLeavingAsync();
        if (!saved)
        {
            return;
        }

        await navigationService.NavigateToAsync<ImportConversationsViewModel>();
    }

    [RelayCommand]
    private async Task AddProductAsync()
    {
        AddProductItem(new ProductEditViewModel());
        IsModified = true;
        await AutoSaveCheckpointAsync();
    }

    [RelayCommand]
    private async Task RemoveProductAsync(ProductEditViewModel? product)
    {
        if (product is null)
        {
            return;
        }

        if (!dialogService.Confirm("Remove product", "Do you want to remove this product from the business profile?"))
        {
            return;
        }

        Untrack(product);
        Products.Remove(product);
        IsModified = true;
        NotifyCollectionState();
        await AutoSaveCheckpointAsync();
    }

    [RelayCommand]
    private async Task AddIntentAsync()
    {
        IntentEditorDialogResult? result = intentEditorDialogService.ShowIntentDialog(null);
        if (result is null)
        {
            return;
        }

        IntentEditViewModel intent = new();
        intent.Apply(result);
        AddIntentItem(intent);
        IsModified = true;
        await AutoSaveCheckpointAsync();
    }

    [RelayCommand]
    private async Task EditIntentAsync(IntentEditViewModel? intent)
    {
        if (intent is null)
        {
            return;
        }

        IntentEditorDialogResult? result = intentEditorDialogService.ShowIntentDialog(intent);
        if (result is null)
        {
            return;
        }

        intent.Apply(result);
        IsModified = true;
        await AutoSaveCheckpointAsync();
    }

    [RelayCommand]
    private async Task RemoveIntentAsync(IntentEditViewModel? intent)
    {
        if (intent is null)
        {
            return;
        }

        if (!dialogService.Confirm("Delete intent", "Do you want to delete this intent and its examples?"))
        {
            return;
        }

        Untrack(intent);
        Intents.Remove(intent);
        IsModified = true;
        NotifyCollectionState();
        await AutoSaveCheckpointAsync();
    }

    [RelayCommand]
    private async Task AddGlossaryTermAsync()
    {
        AddGlossaryItem(new GlossaryTermEditViewModel());
        IsModified = true;
        await AutoSaveCheckpointAsync();
    }

    [RelayCommand]
    private async Task RemoveGlossaryTermAsync(GlossaryTermEditViewModel? term)
    {
        if (term is null)
        {
            return;
        }

        if (!dialogService.Confirm("Remove glossary term", "Do you want to remove this glossary term?"))
        {
            return;
        }

        Untrack(term);
        Glossary.Remove(term);
        IsModified = true;
        NotifyCollectionState();
        await AutoSaveCheckpointAsync();
    }

    [RelayCommand]
    private async Task AddRoutingRuleAsync()
    {
        AddRoutingRuleItem(new RoutingRuleEditViewModel());
        IsModified = true;
        await AutoSaveCheckpointAsync();
    }

    [RelayCommand]
    private async Task RemoveRoutingRuleAsync(RoutingRuleEditViewModel? rule)
    {
        if (rule is null)
        {
            return;
        }

        if (!dialogService.Confirm("Remove routing rule", "Do you want to remove this routing rule?"))
        {
            return;
        }

        Untrack(rule);
        RoutingRules.Remove(rule);
        IsModified = true;
        NotifyCollectionState();
        await AutoSaveCheckpointAsync();
    }

    partial void OnNameChanged(string value)
    {
        MarkModified();
    }

    partial void OnIndustryChanged(string value)
    {
        MarkModified();
    }

    partial void OnLanguageChanged(string value)
    {
        MarkModified();
    }

    partial void OnDescriptionChanged(string value)
    {
        MarkModified();
    }

    partial void OnSelectedTabIndexChanged(int value)
    {
        if (isLoading || !IsModified)
        {
            return;
        }

        _ = AutoSaveCheckpointAsync();
    }

    partial void OnIsModifiedChanged(bool value)
    {
        OnPropertyChanged(nameof(ModificationStatus));
    }

    partial void OnIsBusyChanged(bool value)
    {
        NotifyImportConversationsState();
    }

    public Task<bool> AutoSaveBeforeLeavingAsync()
    {
        return SaveProfileAsync("Business profile autosaved.", true, true);
    }

    private async Task LoadAsync()
    {
        try
        {
            isLoading = true;
            IsBusy = true;
            ErrorMessage = null;
            StatusMessage = null;
            string projectId = RequireProjectId();
            BusinessProfile? profile = await repository.LoadAsync(projectId, CancellationToken.None);
            bool loadedFromDisk = profile is not null;

            if (profile is null)
            {
                ProjectMetadata? project = sessionState.CurrentProject;
                profile = new BusinessProfile
                {
                    Format = SchemaFormats.BusinessProfile,
                    Version = SchemaFormats.BusinessProfileVersion,
                    Business = new BusinessInfo
                    {
                        Id = projectId,
                        Name = project?.Name ?? string.Empty,
                        Industry = project?.Industry ?? string.Empty,
                        Language = project?.Language ?? "pt-BR",
                        Description = project?.Description
                    }
                };
            }

            PopulateFromProfile(profile, false, loadedFromDisk);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to load business profile for project {ProjectId}.", sessionState.CurrentProjectId);
            ErrorMessage = UserFacingExceptionMessage.From(exception);
        }
        finally
        {
            isLoading = false;
            IsBusy = false;
            NotifyImportConversationsState();
        }
    }

    private void PopulateFromProfile(BusinessProfile profile, bool markModified, bool updateSession = false)
    {
        ClearCollections();
        Name = profile.Business.Name;
        Industry = profile.Business.Industry;
        Language = profile.Business.Language;
        Description = profile.Business.Description ?? string.Empty;

        foreach (BusinessProduct product in profile.Products)
        {
            AddProductItem(new ProductEditViewModel(product));
        }

        foreach (IntentDefinition intent in profile.Intents)
        {
            AddIntentItem(new IntentEditViewModel(intent));
        }

        foreach (GlossaryTerm term in profile.Glossary)
        {
            AddGlossaryItem(new GlossaryTermEditViewModel(term));
        }

        foreach (RoutingRule rule in profile.RoutingRules)
        {
            AddRoutingRuleItem(new RoutingRuleEditViewModel(rule));
        }

        if (updateSession)
        {
            sessionState.CurrentBusinessProfile = profile;
        }
        NotifyCollectionState();
        IsModified = markModified;
        NotifyImportConversationsState();
    }

    private BusinessProfile BuildProfile(string projectId)
    {
        return BusinessProfileDraftMapper.BuildProfile(
            projectId,
            Name,
            Industry,
            Language,
            Description,
            Products,
            Intents,
            Glossary,
            RoutingRules);
    }

    private Task<bool> AutoSaveCheckpointAsync()
    {
        return SaveProfileAsync("Business profile autosaved.", true, false);
    }

    private async Task<bool> SaveProfileAsync(string? successMessage, bool showStatus, bool force)
    {
        if (isLoading)
        {
            return true;
        }

        if (!force && !IsModified)
        {
            return true;
        }

        await saveSemaphore.WaitAsync();

        try
        {
            IsBusy = true;
            ErrorMessage = null;

            string projectId = RequireProjectId();
            BusinessProfile profile = BuildProfile(projectId);
            await repository.SaveAsync(projectId, profile, CancellationToken.None);

            ProjectMetadata metadata = await projectRepository.SynchronizeBusinessProfileSummaryAsync(projectId, profile, CancellationToken.None);
            sessionState.CurrentProject = metadata;
            sessionState.CurrentBusinessProfile = profile;
            IsModified = false;
            OnPropertyChanged(nameof(ProjectName));

            if (showStatus && !string.IsNullOrWhiteSpace(successMessage))
            {
                StatusMessage = successMessage;
            }

            return true;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to save business profile for project {ProjectId}.", sessionState.CurrentProjectId);
            ErrorMessage = UserFacingExceptionMessage.From(exception);
            return false;
        }
        finally
        {
            IsBusy = false;
            saveSemaphore.Release();
            NotifyImportConversationsState();
        }
    }

    private string RequireProjectId()
    {
        return sessionState.CurrentProjectId ?? throw new InvalidOperationException("No project is currently open.");
    }

    private void ClearCollections()
    {
        foreach (ProductEditViewModel product in Products)
        {
            Untrack(product);
        }

        foreach (IntentEditViewModel intent in Intents)
        {
            Untrack(intent);
        }

        foreach (GlossaryTermEditViewModel term in Glossary)
        {
            Untrack(term);
        }

        foreach (RoutingRuleEditViewModel rule in RoutingRules)
        {
            Untrack(rule);
        }

        Products.Clear();
        Intents.Clear();
        Glossary.Clear();
        RoutingRules.Clear();
    }

    private void AddProductItem(ProductEditViewModel product)
    {
        Track(product);
        Products.Add(product);
        NotifyCollectionState();
    }

    private void AddIntentItem(IntentEditViewModel intent)
    {
        Track(intent);
        Intents.Add(intent);
        NotifyCollectionState();
    }

    private void AddGlossaryItem(GlossaryTermEditViewModel term)
    {
        Track(term);
        Glossary.Add(term);
        NotifyCollectionState();
    }

    private void AddRoutingRuleItem(RoutingRuleEditViewModel rule)
    {
        Track(rule);
        RoutingRules.Add(rule);
        NotifyCollectionState();
    }

    private void Track(INotifyPropertyChanged item)
    {
        item.PropertyChanged += OnItemPropertyChanged;
    }

    private void Untrack(INotifyPropertyChanged item)
    {
        item.PropertyChanged -= OnItemPropertyChanged;
    }

    private void OnItemPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        MarkModified();
    }

    private void OnCollectionChanged()
    {
        NotifyCollectionState();
        MarkModified();
    }

    private void NotifyCollectionState()
    {
        OnPropertyChanged(nameof(HasProducts));
        OnPropertyChanged(nameof(HasIntents));
        OnPropertyChanged(nameof(HasGlossary));
        OnPropertyChanged(nameof(HasRoutingRules));
        NotifyImportConversationsState();
    }

    private void MarkModified()
    {
        if (!isLoading)
        {
            IsModified = true;
        }

        NotifyImportConversationsState();
    }

    private void NotifyImportConversationsState()
    {
        OnPropertyChanged(nameof(CanImportConversations));
        ImportConversationsCommand.NotifyCanExecuteChanged();
    }

    private void OnNavigationRequested(object? sender, NavigationRequestedEventArgs e)
    {
        if (!ReferenceEquals(navigationService.CurrentViewModel, this))
        {
            return;
        }

        if (!IsModified)
        {
            return;
        }

        bool discard = dialogService.Confirm(
            "Discard unsaved changes?",
            "You have unsaved changes in the business profile. If you leave now, they will be discarded. Do you want to discard them?");

        if (!discard)
        {
            e.Cancel = true;
        }
    }

    public void Dispose()
    {
        navigationService.NavigationRequested -= OnNavigationRequested;
        saveSemaphore.Dispose();
    }

}
