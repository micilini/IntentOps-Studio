using IntentOps.Contracts.Models;
using IntentOps.Contracts.Options;

namespace IntentOps.Core.Training;

public sealed class TrainingDatasetValidator
{
    private const double ImbalanceRatioThreshold = 3d;

    public TrainingValidationResult Validate(IntentDataset dataset, TrainingOptions options)
    {
        ArgumentNullException.ThrowIfNull(dataset);
        ArgumentNullException.ThrowIfNull(options);

        List<string> errors = new();
        List<string> warnings = new();

        if (string.IsNullOrWhiteSpace(dataset.BusinessProfileId))
        {
            errors.Add("Business profile id is required.");
        }

        if (string.IsNullOrWhiteSpace(dataset.DatasetId))
        {
            errors.Add("Dataset id is required.");
        }

        if (dataset.Samples.Count < options.MinimumSamples)
        {
            errors.Add($"Dataset requires at least {options.MinimumSamples} samples.");
        }

        foreach (IntentDatasetSample sample in dataset.Samples)
        {
            if (string.IsNullOrWhiteSpace(sample.Text))
            {
                errors.Add("Dataset contains a sample without text.");
                break;
            }

            if (string.IsNullOrWhiteSpace(sample.Intent))
            {
                errors.Add("Dataset contains a sample without intent.");
                break;
            }
        }

        IGrouping<string, IntentDatasetSample>[] groups = dataset.Samples
            .Where(sample => !string.IsNullOrWhiteSpace(sample.Intent))
            .GroupBy(sample => sample.Intent, StringComparer.Ordinal)
            .ToArray();

        if (groups.Length < 2)
        {
            errors.Add("Dataset requires at least two intents.");
        }

        foreach (IGrouping<string, IntentDatasetSample> group in groups)
        {
            if (group.Count() < options.MinimumSamplesPerIntent)
            {
                errors.Add($"Intent {group.Key} requires at least {options.MinimumSamplesPerIntent} samples.");
            }
        }

        if (groups.Length > 1)
        {
            int min = groups.Min(group => group.Count());
            int max = groups.Max(group => group.Count());
            if (min > 0 && (double)max / min >= ImbalanceRatioThreshold)
            {
                warnings.Add("Dataset classes are strongly imbalanced.");
            }
        }

        return new TrainingValidationResult
        {
            CanTrain = errors.Count == 0,
            Errors = errors,
            Warnings = warnings
        };
    }
}
