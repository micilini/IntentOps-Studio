using FluentAssertions;
using IntentOps.Contracts.Models;
using IntentOps.Core.Evaluation;
using IntentOps.Core.Persistence;
using IntentOps.Core.Tests.TestInfrastructure;

namespace IntentOps.Core.Tests.Evaluation;

public sealed class EvaluationRepositoryTests
{
    [Fact]
    public async Task Saves_and_loads_evaluation_metrics()
    {
        using TempDirectoryFixture fixture = new();
        EvaluationRepository repository = await CreateRepositoryAsync(fixture);

        EvaluationMetrics saved = await repository.SaveAsync("project-a", "model-a", CreateMetrics(), CancellationToken.None);
        EvaluationMetrics? loaded = await repository.LoadByModelIdAsync("project-a", "model-a", CancellationToken.None);

        loaded.Should().NotBeNull();
        loaded!.EvaluationId.Should().Be(saved.EvaluationId);
        loaded.Accuracy.Should().Be(0.8);
        loaded.ModelId.Should().Be("model-a");
    }

    [Fact]
    public async Task Persists_confusion_matrix_json()
    {
        using TempDirectoryFixture fixture = new();
        EvaluationRepository repository = await CreateRepositoryAsync(fixture);

        await repository.SaveAsync("project-a", "model-a", CreateMetrics(), CancellationToken.None);
        EvaluationMetrics? loaded = await repository.LoadByModelIdAsync("project-a", "model-a", CancellationToken.None);

        loaded!.ConfusionMatrix.Should().Contain(cell => cell.ActualIntent == "billing" && cell.PredictedIntent == "cancel" && cell.Count == 1);
        loaded.PerIntentMetrics.Should().Contain(metric => metric.Intent == "billing" && metric.Status == "Strong");
    }

    [Fact]
    public async Task LoadLatestAsync_returns_most_recent_evaluation()
    {
        using TempDirectoryFixture fixture = new();
        EvaluationRepository repository = await CreateRepositoryAsync(fixture);

        await repository.SaveAsync("project-a", "model-a", CreateMetrics(accuracy: 0.6), CancellationToken.None);
        await repository.SaveAsync("project-a", "model-b", CreateMetrics(accuracy: 0.9), CancellationToken.None);

        EvaluationMetrics? latest = await repository.LoadLatestAsync("project-a", CancellationToken.None);

        latest!.ModelId.Should().Be("model-b");
        latest.Accuracy.Should().Be(0.9);
    }

    [Fact]
    public async Task LoadByModelIdAsync_returns_matching_evaluation()
    {
        using TempDirectoryFixture fixture = new();
        EvaluationRepository repository = await CreateRepositoryAsync(fixture);

        await repository.SaveAsync("project-a", "model-a", CreateMetrics(accuracy: 0.6), CancellationToken.None);
        await repository.SaveAsync("project-a", "model-b", CreateMetrics(accuracy: 0.9), CancellationToken.None);

        EvaluationMetrics? loaded = await repository.LoadByModelIdAsync("project-a", "model-a", CancellationToken.None);

        loaded!.ModelId.Should().Be("model-a");
        loaded.Accuracy.Should().Be(0.6);
    }

    [Fact]
    public async Task SaveAsync_sanitizes_nan_and_infinity()
    {
        using TempDirectoryFixture fixture = new();
        EvaluationRepository repository = await CreateRepositoryAsync(fixture);
        EvaluationMetrics metrics = new()
        {
            Accuracy = double.NaN,
            MacroF1 = double.PositiveInfinity,
            MicroF1 = double.NegativeInfinity,
            LogLoss = double.NaN
        };

        EvaluationMetrics saved = await repository.SaveAsync("project-a", "model-a", metrics, CancellationToken.None);

        saved.Accuracy.Should().Be(0);
        saved.MacroF1.Should().Be(0);
        saved.MicroF1.Should().Be(0);
        saved.LogLoss.Should().Be(0);
    }

    private static async Task<EvaluationRepository> CreateRepositoryAsync(TempDirectoryFixture fixture)
    {
        LocalAppDataPathProvider paths = new(fixture.RootPath);
        SqliteProjectDatabase database = new(paths.GetProjectDatabasePath("project-a"));
        await database.EnsureCreatedAsync(CancellationToken.None);
        InMemoryProjectDatabaseSecretStore secrets = new();
        ProjectDatabaseFactory factory = new(paths, secrets);
        return new EvaluationRepository(paths, new EvaluationIdGenerator(), factory);
    }

    private static EvaluationMetrics CreateMetrics(double accuracy = 0.8)
    {
        return new EvaluationMetrics
        {
            Accuracy = accuracy,
            MacroF1 = 0.7,
            MicroF1 = accuracy,
            LogLoss = 0.4,
            PerIntentMetrics =
            [
                new PerIntentMetric { Intent = "billing", Precision = 1, Recall = 1, F1 = 1, Support = 2, Status = "Strong" }
            ],
            ConfusionMatrix =
            [
                new ConfusionMatrixCell { ActualIntent = "billing", PredictedIntent = "billing", Count = 2 },
                new ConfusionMatrixCell { ActualIntent = "billing", PredictedIntent = "cancel", Count = 1 }
            ]
        };
    }
}
