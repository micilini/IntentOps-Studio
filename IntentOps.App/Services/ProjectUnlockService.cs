using IntentOps.App.Views.Dialogs;
using IntentOps.Contracts.Abstractions;
using IntentOps.Contracts.Models;
using IntentOps.Core.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;

namespace IntentOps.App.Services;

public sealed class ProjectUnlockService
{
    private const int SqliteNotADatabase = 26;
    private const string UnlockFailedMessage = "Could not unlock the encrypted project. Check the password and try again.";
    private const string OpenFailedMessage = "Could not open this project database. Check the log for details.";
    private const string MetadataMismatchMessage = "This project database could not be opened. The project metadata says it is not encrypted, but the database looks encrypted or corrupted. Restore a valid project backup or create a new project and import the business profile again.";

    private readonly ProjectDatabaseEncryptionService encryptionService;
    private readonly IProjectDatabaseSecretStore secretStore;
    private readonly ProjectDatabaseFactory databaseFactory;
    private readonly IUnlockProjectDialogService unlockProjectDialogService;
    private readonly ILogger<ProjectUnlockService> logger;

    public ProjectUnlockService(
        ProjectDatabaseEncryptionService encryptionService,
        IProjectDatabaseSecretStore secretStore,
        ProjectDatabaseFactory databaseFactory,
        IUnlockProjectDialogService unlockProjectDialogService,
        ILogger<ProjectUnlockService> logger)
    {
        this.encryptionService = encryptionService;
        this.secretStore = secretStore;
        this.databaseFactory = databaseFactory;
        this.unlockProjectDialogService = unlockProjectDialogService;
        this.logger = logger;
    }

    public async Task<ProjectUnlockResult> EnsureUnlockedAsync(ProjectMetadata metadata, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(metadata);

        if (!encryptionService.IsEncrypted(metadata))
        {
            return await ValidateDatabaseAsync(
                metadata.Id,
                MetadataMismatchMessage,
                OpenFailedMessage,
                ct);
        }

        if (secretStore.GetDatabasePassword(metadata.Id) is not null)
        {
            ProjectUnlockResult existingSecretResult = await ValidateDatabaseAsync(
                metadata.Id,
                UnlockFailedMessage,
                OpenFailedMessage,
                ct);

            if (existingSecretResult.IsUnlocked)
            {
                return existingSecretResult;
            }

            secretStore.ClearDatabasePassword(metadata.Id);
        }

        UnlockProjectDialogResult? unlock = unlockProjectDialogService.ShowUnlockProjectDialog(metadata);
        if (unlock is null)
        {
            return ProjectUnlockResult.Canceled();
        }

        try
        {
            string derivedPassword = encryptionService.DeriveDatabasePassword(metadata.Security!, unlock.Password);
            secretStore.SetDatabasePassword(metadata.Id, derivedPassword);

            ProjectUnlockResult result = await ValidateDatabaseAsync(
                metadata.Id,
                UnlockFailedMessage,
                OpenFailedMessage,
                ct);

            if (!result.IsUnlocked)
            {
                secretStore.ClearDatabasePassword(metadata.Id);
            }

            return result;
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Failed to unlock encrypted project {ProjectId}.", metadata.Id);
            secretStore.ClearDatabasePassword(metadata.Id);
            return ProjectUnlockResult.Failure(ContainsSqliteNotADatabase(exception) ? UnlockFailedMessage : OpenFailedMessage);
        }
    }

    private async Task<ProjectUnlockResult> ValidateDatabaseAsync(
        string projectId,
        string sqliteNotADatabaseMessage,
        string openFailedMessage,
        CancellationToken ct)
    {
        try
        {
            SqliteProjectDatabase database = databaseFactory.Create(projectId);
            await database.MigrateAsync(ct);
            return ProjectUnlockResult.Success();
        }
        catch (SqliteException exception) when (exception.SqliteErrorCode == SqliteNotADatabase)
        {
            logger.LogWarning(exception, "Project database validation failed for project {ProjectId}.", projectId);
            return ProjectUnlockResult.Failure(sqliteNotADatabaseMessage);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Failed to open project database for project {ProjectId}.", projectId);
            return ProjectUnlockResult.Failure(openFailedMessage);
        }
    }

    private static bool ContainsSqliteNotADatabase(Exception exception)
    {
        if (exception is SqliteException sqliteException && sqliteException.SqliteErrorCode == SqliteNotADatabase)
        {
            return true;
        }

        return exception.InnerException is not null && ContainsSqliteNotADatabase(exception.InnerException);
    }
}
