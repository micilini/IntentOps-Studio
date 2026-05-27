namespace IntentOps.App.Services;

public interface IFileDialogService
{
    string? PickProjectFile(string initialDirectory);
    string? PickBusinessProfileFile(string initialDirectory);
    string? PickBusinessProfileExportPath(string initialDirectory, string suggestedFileName);
    string? OpenConversationImportFile();
    string? PickDatasetExportPath(string extension, string suggestedFileName);
    string? PickDatasetPackageExportPath(string suggestedFileName);
    string? OpenDatasetPackageFile();
    string? PickModelExportPath(string suggestedFileName);
    string? OpenModelPackageFile();
    string? PickRecommendationsExportPath(string suggestedFileName);
    string? PickGapsExportPath(string suggestedFileName);
    string? PickProjectBackupExportPath(string suggestedFileName);
    string? OpenProjectBackupFile();
}
