using System.Text.Json;
using FluentAssertions;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Schemas;
using IntentOps.Core.Persistence;
using IntentOps.Core.Tests.TestInfrastructure;
using IntentOps.Core.Training;

namespace IntentOps.Core.Tests.Training;

public sealed class ModelHistoryRepositoryTests
{
    [Fact]
    public async Task Model_history_groups_runs_by_family_id()
    {
        using TempDirectoryFixture fixture = new();
        LocalAppDataPathProvider paths = new(fixture.RootPath);
        string projectId = "project_1";
        string directory = paths.GetProjectModelsDirectory(projectId);
        Directory.CreateDirectory(directory);
        await WriteRunAsync(directory, "family_a-v1", "family_a", "Family A", "dataset_1");
        await WriteRunAsync(directory, "family_a-v2", "family_a", "Family A", "dataset_2");

        IReadOnlyList<ModelHistoryFamily> history = await new ModelHistoryRepository(paths).LoadHistoryAsync(projectId, CancellationToken.None);

        history.Should().ContainSingle();
        history[0].Runs.Should().HaveCount(2);
    }

    [Fact]
    public async Task Model_history_infers_family_id_for_legacy_manifest()
    {
        using TempDirectoryFixture fixture = new();
        LocalAppDataPathProvider paths = new(fixture.RootPath);
        string projectId = "project_1";
        string directory = paths.GetProjectModelsDirectory(projectId);
        Directory.CreateDirectory(directory);
        await WriteRunAsync(directory, "legacy_model-v3", null, null, "dataset_1");

        IReadOnlyList<ModelHistoryFamily> history = await new ModelHistoryRepository(paths).LoadHistoryAsync(projectId, CancellationToken.None);

        history.Should().ContainSingle();
        history[0].ModelFamilyId.Should().Be("legacy_model");
    }

    [Fact]
    public async Task Model_history_ignores_manifest_without_zip()
    {
        using TempDirectoryFixture fixture = new();
        LocalAppDataPathProvider paths = new(fixture.RootPath);
        string projectId = "project_1";
        string directory = paths.GetProjectModelsDirectory(projectId);
        Directory.CreateDirectory(directory);
        ModelManifest manifest = Manifest("missing_model-v1", "dataset_1", "family", "Family");
        await File.WriteAllTextAsync(Path.Combine(directory, "missing_model-v1.manifest.json"), JsonSerializer.Serialize(manifest));

        IReadOnlyList<ModelHistoryFamily> history = await new ModelHistoryRepository(paths).LoadHistoryAsync(projectId, CancellationToken.None);

        history.Should().BeEmpty();
    }

    private static async Task WriteRunAsync(string directory, string modelId, string? familyId, string? familyName, string datasetId)
    {
        await File.WriteAllTextAsync(Path.Combine(directory, $"{modelId}.zip"), "");
        ModelManifest manifest = Manifest(modelId, datasetId, familyId, familyName);
        await File.WriteAllTextAsync(Path.Combine(directory, $"{modelId}.manifest.json"), JsonSerializer.Serialize(manifest));
    }

    private static ModelManifest Manifest(string modelId, string datasetId, string? familyId, string? familyName)
    {
        return new ModelManifest
        {
            Format = SchemaFormats.ModelManifest,
            Version = SchemaFormats.ModelManifestVersion,
            ModelId = modelId,
            ModelFamilyId = familyId,
            ModelFamilyName = familyName,
            ModelType = "mlnet",
            BusinessProfileId = "business_1",
            DatasetId = datasetId,
            CreatedAt = DateTimeOffset.UtcNow,
            Metrics = new EvaluationMetrics { Accuracy = 0.8, MacroF1 = 0.7, MicroF1 = 0.8, LogLoss = 0.2 },
            Intents = ["billing"]
        };
    }
}
