using FluentAssertions;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Options;
using IntentOps.Contracts.Schemas;
using IntentOps.Core.Evaluation;
using IntentOps.Core.Persistence;
using IntentOps.Core.Tests.TestInfrastructure;
using IntentOps.Core.Training;

namespace IntentOps.Core.Tests.Evaluation;

public sealed class MlNetIntentClassifierEvaluatorTests
{
    [Fact]
    public async Task EvaluateAsync_rejects_missing_model_path()
    {
        MlNetIntentClassifierEvaluator evaluator = CreateEvaluator();

        Func<Task> act = () => evaluator.EvaluateAsync("missing.zip", CreateTrainingDataset(), new EvaluationOptions(), CancellationToken.None);

        await act.Should().ThrowAsync<FileNotFoundException>();
    }

    [Fact]
    public async Task EvaluateAsync_rejects_dataset_with_less_than_two_intents()
    {
        using TempDirectoryFixture fixture = new();
        MlNetIntentClassifierTrainer trainer = CreateTrainer(fixture);
        TrainingResult result = await trainer.TrainAsync(CreateTrainingDataset(), CreateTrainingOptions(), null, CancellationToken.None);
        MlNetIntentClassifierEvaluator evaluator = CreateEvaluator();
        IntentDataset invalidDataset = CreateDataset([("cancel_subscription", CancelSamples.Take(10).ToArray())]);

        Func<Task> act = () => evaluator.EvaluateAsync(result.ModelPath, invalidDataset, new EvaluationOptions(), CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*at least two intents*");
    }

    [Fact]
    public async Task EvaluateAsync_returns_metrics_for_saved_model()
    {
        using TempDirectoryFixture fixture = new();
        MlNetIntentClassifierTrainer trainer = CreateTrainer(fixture);
        IntentDataset dataset = CreateTrainingDataset();
        TrainingResult result = await trainer.TrainAsync(dataset, CreateTrainingOptions(), null, CancellationToken.None);
        MlNetIntentClassifierEvaluator evaluator = CreateEvaluator();

        EvaluationMetrics metrics = await evaluator.EvaluateAsync(result.ModelPath, dataset, new EvaluationOptions { Seed = 42, TestFraction = 0.25 }, CancellationToken.None);

        metrics.Accuracy.Should().BeInRange(0, 1);
        metrics.MacroF1.Should().BeInRange(0, 1);
        metrics.MicroF1.Should().BeInRange(0, 1);
        metrics.LogLoss.Should().BeGreaterThanOrEqualTo(0);
        metrics.PerIntentMetrics.Should().NotBeEmpty();
        metrics.ConfusionMatrix.Should().NotBeEmpty();
    }

    private static MlNetIntentClassifierEvaluator CreateEvaluator()
    {
        return new MlNetIntentClassifierEvaluator(new ConfusionMatrixBuilder(), new PerIntentMetricsCalculator());
    }

    private static MlNetIntentClassifierTrainer CreateTrainer(TempDirectoryFixture fixture)
    {
        LocalAppDataPathProvider paths = new(fixture.RootPath);
        return new MlNetIntentClassifierTrainer(paths, new TrainingDatasetValidator(), new ModelIdGenerator(), new ModelManifestWriter());
    }

    private static TrainingOptions CreateTrainingOptions()
    {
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
}
