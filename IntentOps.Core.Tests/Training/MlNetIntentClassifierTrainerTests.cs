using FluentAssertions;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Options;
using IntentOps.Contracts.Schemas;
using IntentOps.Core.Persistence;
using IntentOps.Core.Tests.TestInfrastructure;
using IntentOps.Core.Training;

namespace IntentOps.Core.Tests.Training;

public sealed class MlNetIntentClassifierTrainerTests
{
    [Fact]
    public async Task TrainAsync_rejects_dataset_with_less_than_two_intents()
    {
        using TempDirectoryFixture fixture = new();
        MlNetIntentClassifierTrainer trainer = CreateTrainer(fixture);
        IntentDataset dataset = CreateDataset([("cancel_subscription", CancelSamples.Take(10).ToArray())]);

        Func<Task> act = () => trainer.TrainAsync(dataset, CreateOptions(fixture), null, CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*at least two intents*");
    }

    [Fact]
    public async Task TrainAsync_saves_model_zip()
    {
        using TempDirectoryFixture fixture = new();
        MlNetIntentClassifierTrainer trainer = CreateTrainer(fixture);

        TrainingResult result = await trainer.TrainAsync(CreateTrainingDataset(), CreateOptions(fixture), null, CancellationToken.None);

        File.Exists(result.ModelPath).Should().BeTrue();
        Path.GetExtension(result.ModelPath).Should().Be(".zip");
    }

    [Fact]
    public async Task TrainAsync_saves_manifest_json()
    {
        using TempDirectoryFixture fixture = new();
        MlNetIntentClassifierTrainer trainer = CreateTrainer(fixture);

        TrainingResult result = await trainer.TrainAsync(CreateTrainingDataset(), CreateOptions(fixture), null, CancellationToken.None);

        File.Exists(result.ManifestPath).Should().BeTrue();
        Path.GetFileName(result.ManifestPath).Should().Be($"{result.ModelId}.manifest.json");
    }

    [Fact]
    public async Task TrainAsync_returns_metrics()
    {
        using TempDirectoryFixture fixture = new();
        MlNetIntentClassifierTrainer trainer = CreateTrainer(fixture);

        TrainingResult result = await trainer.TrainAsync(CreateTrainingDataset(), CreateOptions(fixture), null, CancellationToken.None);

        result.Metrics.Accuracy.Should().BeInRange(0, 1);
        result.Metrics.MacroF1.Should().BeInRange(0, 1);
        result.Metrics.MicroF1.Should().BeInRange(0, 1);
        result.Metrics.LogLoss.Should().BeGreaterThanOrEqualTo(0);
        result.Metrics.PerIntentMetrics.Should().NotBeEmpty();
    }

    [Fact]
    public async Task TrainAsync_sets_macro_f1_from_average_per_intent_f1()
    {
        using TempDirectoryFixture fixture = new();
        MlNetIntentClassifierTrainer trainer = CreateTrainer(fixture);

        TrainingResult result = await trainer.TrainAsync(CreateTrainingDataset(), CreateOptions(fixture), null, CancellationToken.None);

        double expectedMacroF1 = result.Metrics.PerIntentMetrics.Count == 0
            ? 0d
            : result.Metrics.PerIntentMetrics.Average(metric => metric.F1);

        result.Metrics.MacroF1.Should().BeApproximately(expectedMacroF1, 0.000001);
        result.Manifest.Metrics.MacroF1.Should().BeApproximately(expectedMacroF1, 0.000001);
    }

    [Fact]
    public async Task TrainAsync_sets_manifest_schema_fields()
    {
        using TempDirectoryFixture fixture = new();
        MlNetIntentClassifierTrainer trainer = CreateTrainer(fixture);

        TrainingResult result = await trainer.TrainAsync(CreateTrainingDataset(), CreateOptions(fixture), null, CancellationToken.None);

        result.Manifest.Format.Should().Be(SchemaFormats.ModelManifest);
        result.Manifest.Version.Should().Be(SchemaFormats.ModelManifestVersion);
        result.Manifest.ModelType.Should().Be("mlnet-text-classification");
        result.Manifest.BusinessProfileId.Should().Be("securephone-demo");
        result.Manifest.DatasetId.Should().Be("dataset_training_001");
        result.Manifest.Intents.Should().Equal("billing_issue", "cancel_subscription");
    }

    [Fact]
    public async Task TrainAsync_does_not_leave_model_zip_when_manifest_fails()
    {
        using TempDirectoryFixture fixture = new();
        MlNetIntentClassifierTrainer trainer = CreateTrainer(fixture, new FailingModelManifestWriter());

        Func<Task> act = () => trainer.TrainAsync(CreateTrainingDataset(), CreateOptions(fixture), null, CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Manifest write failed for test.");

        string modelsDirectory = Path.Combine(fixture.RootPath, "projects", "securephone-demo", "models");
        Directory.Exists(modelsDirectory).Should().BeTrue();
        Directory.EnumerateFiles(modelsDirectory, "*.zip").Should().BeEmpty();
    }

    private static MlNetIntentClassifierTrainer CreateTrainer(TempDirectoryFixture fixture, IModelManifestWriter? manifestWriter = null)
    {
        LocalAppDataPathProvider paths = new(fixture.RootPath);
        return new MlNetIntentClassifierTrainer(paths, new TrainingDatasetValidator(), new ModelIdGenerator(), manifestWriter ?? new ModelManifestWriter());
    }

    private static TrainingOptions CreateOptions(TempDirectoryFixture fixture)
    {
        _ = fixture;
        return new TrainingOptions
        {
            ProjectId = "securephone-demo",
            MinimumSamples = 10,
            MinimumSamplesPerIntent = 3,
            MaximumTrainingIterations = 10,
            TrainTestSplitFraction = 0.25,
            Seed = 42
        };
    }

    private static IntentDataset CreateTrainingDataset()
    {
        return CreateDataset(
        [
            ("cancel_subscription", CancelSamples),
            ("billing_issue", BillingSamples)
        ]);
    }

    private static IntentDataset CreateDataset(IReadOnlyList<(string Intent, IReadOnlyList<string> Texts)> groups)
    {
        List<IntentDatasetSample> samples = new();
        foreach ((string intent, IReadOnlyList<string> texts) in groups)
        {
            samples.AddRange(texts.Select((text, index) => new IntentDatasetSample
            {
                Text = text,
                Intent = intent,
                SourceConversationId = $"conv_{intent}_{index}",
                ReviewedByHuman = true
            }));
        }

        return new IntentDataset
        {
            Format = SchemaFormats.IntentDataset,
            Version = SchemaFormats.IntentDatasetVersion,
            BusinessProfileId = "securephone-demo",
            DatasetId = "dataset_training_001",
            Language = "pt-BR",
            Samples = samples
        };
    }

    private static readonly string[] CancelSamples =
    [
        "quero cancelar assinatura",
        "cancelar minha conta",
        "encerrar plano agora",
        "nao quero mais servico",
        "cancelar protecao digital",
        "remover assinatura",
        "parar cobranca",
        "finalizar meu plano",
        "cancelar assinatura hoje",
        "desistir do servico"
    ];

    private static readonly string[] BillingSamples =
    [
        "fui cobrado duas vezes",
        "cobranca duplicada",
        "erro na fatura",
        "valor errado no boleto",
        "quero contestar cobranca",
        "pagamento nao reconhecido",
        "fatura veio errada",
        "boleto com valor incorreto",
        "cobranca indevida",
        "problema no pagamento"
    ];

    private sealed class FailingModelManifestWriter : IModelManifestWriter
    {
        public Task<string> WriteAsync(ModelManifest manifest, string manifestPath, CancellationToken ct)
        {
            throw new InvalidOperationException("Manifest write failed for test.");
        }
    }
}
