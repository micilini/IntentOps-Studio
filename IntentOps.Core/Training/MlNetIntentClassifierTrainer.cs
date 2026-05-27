using IntentOps.Contracts.Abstractions;
using IntentOps.Contracts.Events;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Options;
using IntentOps.Contracts.Schemas;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.ML;
using Microsoft.ML.Data;

namespace IntentOps.Core.Training;

public sealed class MlNetIntentClassifierTrainer : IIntentClassifierTrainer
{
    private const string ModelType = "mlnet-text-classification";

    private readonly IAppPathProvider paths;
    private readonly TrainingDatasetValidator validator;
    private readonly ModelIdGenerator modelIdGenerator;
    private readonly IModelManifestWriter manifestWriter;
    private readonly ILogger<MlNetIntentClassifierTrainer> logger;

    public MlNetIntentClassifierTrainer(
        IAppPathProvider paths,
        TrainingDatasetValidator validator,
        ModelIdGenerator modelIdGenerator,
        IModelManifestWriter manifestWriter,
        ILogger<MlNetIntentClassifierTrainer>? logger = null)
    {
        this.paths = paths;
        this.validator = validator;
        this.modelIdGenerator = modelIdGenerator;
        this.manifestWriter = manifestWriter;
        this.logger = logger ?? NullLogger<MlNetIntentClassifierTrainer>.Instance;
    }

    public async Task<TrainingResult> TrainAsync(IntentDataset dataset, TrainingOptions options, IProgress<TrainingProgressEventArgs>? progress, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(dataset);
        ArgumentNullException.ThrowIfNull(options);

        if (string.IsNullOrWhiteSpace(options.ProjectId))
        {
            throw new InvalidOperationException("Project id is required for model training.");
        }

        DateTimeOffset startedAt = DateTimeOffset.UtcNow;
        logger.LogInformation(
            "Starting ML.NET training for project {ProjectId}, dataset {DatasetId}. Samples: {SampleCount}. Max iterations: {Iterations}.",
            options.ProjectId,
            dataset.DatasetId,
            dataset.Samples.Count,
            options.MaximumTrainingIterations);
        Report(progress, 5, "Validation", "Validating dataset...");
        TrainingValidationResult validation = validator.Validate(dataset, options);
        if (!validation.CanTrain)
        {
            logger.LogWarning(
                "Training validation failed for project {ProjectId}, dataset {DatasetId}. Errors: {ErrorCount}.",
                options.ProjectId,
                dataset.DatasetId,
                validation.Errors.Count);
            throw new InvalidOperationException(string.Join(" ", validation.Errors));
        }

        foreach (string warning in validation.Warnings)
        {
            logger.LogWarning("Training validation warning for dataset {DatasetId}: {Warning}", dataset.DatasetId, warning);
        }

        ct.ThrowIfCancellationRequested();
        Report(progress, 15, "Preparation", "Preparing training rows...");
        List<TrainingDataRow> rows = dataset.Samples
            .Select(sample => new TrainingDataRow { Text = sample.Text, Intent = sample.Intent })
            .ToList();
        MLContext mlContext = new(seed: options.Seed);
        IDataView data = mlContext.Data.LoadFromEnumerable(rows);

        Report(progress, 25, "Split", "Splitting train/test data...");
        DataOperationsCatalog.TrainTestData split = mlContext.Data.TrainTestSplit(data, testFraction: options.TrainTestSplitFraction, seed: options.Seed);

        Report(progress, 35, "Vectorization", "Vectorizing text...");
        IEstimator<ITransformer> pipeline = mlContext.Transforms.Conversion.MapValueToKey("Label", nameof(TrainingDataRow.Intent))
            .Append(mlContext.Transforms.Text.FeaturizeText("Features", nameof(TrainingDataRow.Text)))
            .Append(mlContext.MulticlassClassification.Trainers.SdcaMaximumEntropy(
                labelColumnName: "Label",
                featureColumnName: "Features",
                maximumNumberOfIterations: options.MaximumTrainingIterations))
            .Append(mlContext.Transforms.Conversion.MapKeyToValue("PredictedLabel", "PredictedLabel"));

        ct.ThrowIfCancellationRequested();
        Report(progress, 50, "Training", "Training classifier...");
        ITransformer model = pipeline.Fit(split.TrainSet);

        ct.ThrowIfCancellationRequested();
        Report(progress, 75, "Evaluation", "Evaluating model...");
        IDataView predictions = model.Transform(split.TestSet);
        MulticlassClassificationMetrics mlMetrics = mlContext.MulticlassClassification.Evaluate(predictions, labelColumnName: "Label", predictedLabelColumnName: "PredictedLabel");
        IReadOnlyList<TrainingPredictionRow> predictionRows = mlContext.Data.CreateEnumerable<TrainingPredictionRow>(predictions, reuseRowObject: false).ToArray();
        string[] intents = dataset.Samples.Select(sample => sample.Intent).Distinct(StringComparer.Ordinal).OrderBy(intent => intent, StringComparer.Ordinal).ToArray();
        IReadOnlyList<PerIntentMetric> perIntentMetrics = MlNetMetricMapper.BuildPerIntentMetrics(predictionRows, intents);
        EvaluationMetrics metrics = new()
        {
            Accuracy = mlMetrics.MicroAccuracy,
            MicroF1 = mlMetrics.MicroAccuracy,
            MacroF1 = perIntentMetrics.Count == 0 ? 0d : perIntentMetrics.Average(metric => metric.F1),
            LogLoss = mlMetrics.LogLoss,
            PerIntentMetrics = perIntentMetrics,
            ConfusionMatrix = MlNetMetricMapper.BuildConfusionMatrix(predictionRows)
        };
        logger.LogInformation(
            "ML.NET training evaluated dataset {DatasetId}. Accuracy: {Accuracy}. MicroF1: {MicroF1}. MacroF1: {MacroF1}. LogLoss: {LogLoss}.",
            dataset.DatasetId,
            metrics.Accuracy,
            metrics.MicroF1,
            metrics.MacroF1,
            metrics.LogLoss);

        string modelsDirectory = paths.GetProjectModelsDirectory(options.ProjectId);
        string? requestedModelName = ClampText(options.ModelName, 30);
        string? requestedFamilyName = ClampText(options.ModelFamilyName, 30);
        string? requestedNotes = ClampText(options.Notes, 200);
        string modelFamilyId = string.IsNullOrWhiteSpace(options.ModelFamilyId)
            ? modelIdGenerator.CreateSafeFamilyId(requestedModelName, options.ModelIdPrefix)
            : modelIdGenerator.CreateSafeFamilyId(options.ModelFamilyId, options.ModelIdPrefix);
        string modelFamilyName = string.IsNullOrWhiteSpace(requestedFamilyName)
            ? string.IsNullOrWhiteSpace(requestedModelName) ? modelFamilyId : requestedModelName
            : requestedFamilyName;
        string modelId = modelIdGenerator.Generate(modelsDirectory, modelFamilyId);
        ModelFilePaths filePaths = new()
        {
            ModelPath = Path.Combine(modelsDirectory, $"{modelId}.zip"),
            ManifestPath = Path.Combine(modelsDirectory, $"{modelId}.manifest.json")
        };

        ct.ThrowIfCancellationRequested();
        Report(progress, 85, "Persistence", "Saving model package...");
        Directory.CreateDirectory(modelsDirectory);
        await using (FileStream stream = File.Create(filePaths.ModelPath))
        {
            mlContext.Model.Save(model, split.TrainSet.Schema, stream);
        }

        DateTimeOffset finishedAt = DateTimeOffset.UtcNow;
        ModelManifest manifest = new()
        {
            Format = SchemaFormats.ModelManifest,
            Version = SchemaFormats.ModelManifestVersion,
            ModelId = modelId,
            ModelFamilyId = modelFamilyId,
            ModelFamilyName = modelFamilyName,
            DisplayName = modelFamilyName,
            ModelType = ModelType,
            BusinessProfileId = dataset.BusinessProfileId,
            DatasetId = dataset.DatasetId,
            DatasetDisplayName = string.IsNullOrWhiteSpace(dataset.DisplayName) ? dataset.DatasetId : dataset.DisplayName,
            Notes = requestedNotes,
            CreatedAt = finishedAt,
            Metrics = metrics,
            Intents = intents
        };

        try
        {
            Report(progress, 95, "Manifest", "Writing model manifest...");
            await manifestWriter.WriteAsync(manifest, filePaths.ManifestPath, ct);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to write model manifest for model {ModelId}. Attempting to delete model package.", modelId);
            TryDeleteModelPackage(filePaths.ModelPath, modelId);
            throw;
        }

        Report(progress, 100, "Complete", "Training complete.");
        logger.LogInformation(
            "Completed ML.NET training for project {ProjectId}. Model: {ModelId}. Dataset: {DatasetId}.",
            options.ProjectId,
            modelId,
            dataset.DatasetId);
        return new TrainingResult
        {
            ModelId = modelId,
            ModelPath = filePaths.ModelPath,
            ManifestPath = filePaths.ManifestPath,
            DatasetId = dataset.DatasetId,
            Manifest = manifest,
            Metrics = metrics,
            Warnings = validation.Warnings,
            StartedAt = startedAt,
            FinishedAt = finishedAt
        };
    }

    private static void Report(IProgress<TrainingProgressEventArgs>? progress, int percent, string stage, string message)
    {
        progress?.Report(new TrainingProgressEventArgs
        {
            ProgressPercent = percent,
            Stage = stage,
            Message = message
        });
    }

    private static string? ClampText(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        string trimmed = value.Trim();
        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
    }

    private void TryDeleteModelPackage(string modelPath, string modelId)
    {
        try
        {
            if (File.Exists(modelPath))
            {
                File.Delete(modelPath);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(exception, "Failed to delete partial model package for model {ModelId}.", modelId);
        }
    }
}
