using IntentOps.Contracts.Abstractions;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Options;
using IntentOps.Core.Training;
using Microsoft.ML;
using Microsoft.ML.Data;

namespace IntentOps.Core.Evaluation;

public sealed class MlNetIntentClassifierEvaluator : IIntentClassifierEvaluator
{
    private readonly ConfusionMatrixBuilder confusionMatrixBuilder;
    private readonly PerIntentMetricsCalculator perIntentMetricsCalculator;

    public MlNetIntentClassifierEvaluator(
        ConfusionMatrixBuilder confusionMatrixBuilder,
        PerIntentMetricsCalculator perIntentMetricsCalculator)
    {
        this.confusionMatrixBuilder = confusionMatrixBuilder;
        this.perIntentMetricsCalculator = perIntentMetricsCalculator;
    }

    public Task<EvaluationMetrics> EvaluateAsync(string modelPath, IntentDataset dataset, EvaluationOptions options, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(modelPath) || !File.Exists(modelPath))
        {
            throw new FileNotFoundException("Model file could not be found.", modelPath);
        }

        ArgumentNullException.ThrowIfNull(dataset);
        ArgumentNullException.ThrowIfNull(options);

        string[] intents = dataset.Samples
            .Select(sample => sample.Intent)
            .Where(intent => !string.IsNullOrWhiteSpace(intent))
            .Distinct(StringComparer.Ordinal)
            .OrderBy(intent => intent, StringComparer.Ordinal)
            .ToArray();

        if (intents.Length < 2)
        {
            throw new InvalidOperationException("Evaluation requires at least two intents.");
        }

        List<TrainingDataRow> rows = dataset.Samples
            .Where(sample => !string.IsNullOrWhiteSpace(sample.Text) && !string.IsNullOrWhiteSpace(sample.Intent))
            .Select(sample => new TrainingDataRow { Text = sample.Text, Intent = sample.Intent })
            .ToList();

        MLContext mlContext = new(seed: options.Seed);
        IDataView data = mlContext.Data.LoadFromEnumerable(rows);
        DataOperationsCatalog.TrainTestData split = mlContext.Data.TrainTestSplit(data, testFraction: options.TestFraction, seed: options.Seed);
        ct.ThrowIfCancellationRequested();
        ITransformer model = mlContext.Model.Load(modelPath, out _);
        IDataView predictions = model.Transform(split.TestSet);
        MulticlassClassificationMetrics mlMetrics = mlContext.MulticlassClassification.Evaluate(predictions, labelColumnName: "Label", predictedLabelColumnName: "PredictedLabel");
        TrainingPredictionRow[] predictionRows = mlContext.Data.CreateEnumerable<TrainingPredictionRow>(predictions, reuseRowObject: false).ToArray();
        (string Actual, string Predicted)[] predictionPairs = predictionRows.Select(row => (row.Intent, row.PredictedLabel)).ToArray();

        EvaluationMetrics metrics = new()
        {
            Accuracy = Sanitize(mlMetrics.MicroAccuracy),
            MicroF1 = Sanitize(mlMetrics.MicroAccuracy),
            MacroF1 = Sanitize(mlMetrics.MacroAccuracy),
            LogLoss = Sanitize(mlMetrics.LogLoss),
            PerIntentMetrics = perIntentMetricsCalculator.Calculate(predictionPairs, intents, options.MinimumSamplesPerIntent),
            ConfusionMatrix = options.GenerateConfusionMatrix
                ? confusionMatrixBuilder.Build(predictionPairs, intents, includeZeroCells: true)
                : Array.Empty<ConfusionMatrixCell>()
        };

        return Task.FromResult(metrics);
    }

    private static double Sanitize(double value)
    {
        return double.IsNaN(value) || double.IsInfinity(value) ? 0d : value;
    }
}
