using IntentOps.Contracts.Models;
using IntentOps.Core.Persistence;

namespace IntentOps.App.ViewModels;

internal static class ProjectDashboardContentBuilder
{
    public static string GetDatasetStatus(ProjectDashboardSnapshot snapshot, SampleReviewSummary sampleSummary)
    {
        if (snapshot.HasDataset)
        {
            return "Dataset ready";
        }

        if (sampleSummary.Total == 0)
        {
            return "No samples yet";
        }

        if (sampleSummary.Unreviewed > 0)
        {
            return $"{sampleSummary.Unreviewed} samples still need review";
        }

        int reviewedForDataset = sampleSummary.Confirmed + sampleSummary.Corrected;
        return reviewedForDataset == 0
            ? "No confirmed samples yet"
            : $"{reviewedForDataset} samples ready";
    }

    public static string GetModelStatus(ProjectDashboardSnapshot snapshot)
    {
        if (snapshot.HasEvaluation)
        {
            return "Evaluation ready";
        }

        return snapshot.HasModel ? "Model ready" : "Not trained";
    }

    public static string GetReviewSamplesStepMetric(ProjectDashboardSnapshot snapshot, SampleReviewSummary sampleSummary)
    {
        int total = sampleSummary.Total > 0 ? sampleSummary.Total : snapshot.SampleCount;
        int unreviewed = sampleSummary.Total > 0 ? sampleSummary.Unreviewed : snapshot.UnreviewedSampleCount;
        int accepted = sampleSummary.Confirmed + sampleSummary.Corrected;

        if (total == 0)
        {
            return "No samples yet";
        }

        if (unreviewed > 0)
        {
            return $"{unreviewed} unreviewed";
        }

        if (accepted > 0)
        {
            return "All samples reviewed";
        }

        return "Review complete, no dataset-ready samples";
    }
}
