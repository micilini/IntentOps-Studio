using IntentOps.Contracts.Models;

namespace IntentOps.Core.Datasets;

public sealed class DatasetBuildAnalyzer
{
    public DatasetBuildSummary Analyze(IntentDataset dataset, IReadOnlyList<DatasetBuildWarning> warnings)
    {
        int total = dataset.Samples.Count;
        DatasetIntentDistribution[] distribution = dataset.Samples
            .GroupBy(sample => sample.Intent, StringComparer.Ordinal)
            .OrderBy(group => group.Key, StringComparer.Ordinal)
            .Select(group => new DatasetIntentDistribution
            {
                IntentId = group.Key,
                SampleCount = group.Count(),
                Percentage = total == 0 ? 0d : (double)group.Count() / total * 100d
            })
            .ToArray();

        return new DatasetBuildSummary
        {
            DatasetId = dataset.DatasetId,
            TotalSamples = total,
            IntentsCovered = distribution.Length,
            AverageSamplesPerIntent = distribution.Length == 0 ? 0d : (double)total / distribution.Length,
            Distribution = distribution,
            Warnings = warnings
        };
    }
}
