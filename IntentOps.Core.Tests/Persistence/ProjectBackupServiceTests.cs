using FluentAssertions;
using IntentOps.Contracts.Models;
using IntentOps.Core.Persistence;
using IntentOps.Core.Tests.TestInfrastructure;

namespace IntentOps.Core.Tests.Persistence;

public sealed class ProjectBackupServiceTests
{
    [Fact]
    public async Task RestoreAsync_preserves_encrypted_project_security_metadata()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = CreateContext(fixture);

        ProjectMetadata original = await context.ProjectRepository.CreateAsync(
            "Encrypted Demo",
            "Demo",
            "pt-BR",
            "Support",
            "strong-password-123",
            CancellationToken.None);

        string backupPath = Path.Combine(fixture.RootPath, "encrypted.intentops-backup.zip");
        await context.BackupService.ExportAsync(original.Id, backupPath, CancellationToken.None);

        ProjectBackupRestoreResult result = await context.BackupService.RestoreAsync(backupPath, CancellationToken.None);
        ProjectMetadata restored = await context.ProjectRepository.LoadAsync(result.Project.Id, CancellationToken.None)
            ?? throw new InvalidOperationException("Restored project metadata was not found.");

        restored.Security.Should().NotBeNull();
        restored.Security!.Mode.Should().Be(ProjectDatabaseEncryptionService.SqlCipherMode);
        restored.Security.Kdf.Should().Be(original.Security!.Kdf);
        restored.Security.KdfIterations.Should().Be(original.Security.KdfIterations);
        restored.Security.SaltBase64.Should().Be(original.Security.SaltBase64);
    }

    [Fact]
    public async Task RestoreIntoProjectAsync_preserves_encrypted_project_security_metadata()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = CreateContext(fixture);

        ProjectMetadata original = await context.ProjectRepository.CreateAsync(
            "Encrypted Demo",
            "Demo",
            "pt-BR",
            "Support",
            "strong-password-123",
            CancellationToken.None);

        string backupPath = Path.Combine(fixture.RootPath, "encrypted.intentops-backup.zip");
        await context.BackupService.ExportAsync(original.Id, backupPath, CancellationToken.None);

        ProjectBackupRestoreResult result = await context.BackupService.RestoreIntoProjectAsync(
            original.Id,
            backupPath,
            CancellationToken.None);

        ProjectMetadata restored = await context.ProjectRepository.LoadAsync(result.Project.Id, CancellationToken.None)
            ?? throw new InvalidOperationException("Restored project metadata was not found.");

        restored.Security.Should().NotBeNull();
        restored.Security!.Mode.Should().Be(ProjectDatabaseEncryptionService.SqlCipherMode);
        restored.Security.Kdf.Should().Be(original.Security!.Kdf);
        restored.Security.KdfIterations.Should().Be(original.Security.KdfIterations);
        restored.Security.SaltBase64.Should().Be(original.Security.SaltBase64);
    }

    private static TestContext CreateContext(TempDirectoryFixture fixture)
    {
        LocalAppDataPathProvider paths = new(fixture.RootPath);
        RecentProjectsRepository recentProjects = new(paths);
        InMemoryProjectDatabaseSecretStore secrets = new();
        ProjectDatabaseEncryptionService encryptionService = new();
        ProjectDatabaseFactory databaseFactory = new(paths, secrets);
        ProjectRepository projectRepository = new(paths, recentProjects, encryptionService, secrets, databaseFactory);
        ProjectBackupService backupService = new(paths, projectRepository, recentProjects);

        return new TestContext(projectRepository, backupService);
    }

    private sealed record TestContext(
        ProjectRepository ProjectRepository,
        ProjectBackupService BackupService);
}
