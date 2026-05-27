using IntentOps.Core.Persistence;

namespace IntentOps.Core.Dashboard;

public sealed class ProjectDashboardAdvisor
{
    public ProjectDashboardAdvice GetAdvice(ProjectDashboardSnapshot snapshot, BusinessProfileReadiness profileReadiness)
    {
        if (!profileReadiness.IsReady)
        {
            return Create(
                "business-profile",
                "Complete Business Profile",
                $"Before importing conversations, add at least 1 product, 1 intent with an example, 1 glossary term and 1 routing rule. {profileReadiness.Summary}.",
                "Complete Business Profile");
        }

        if (snapshot.ImportCount == 0 || snapshot.ConversationCount == 0 || snapshot.MessageCount == 0)
        {
            return Create("import", "Import conversations", "Bring chatbot exports into this offline project.", "Import conversations");
        }

        if (snapshot.SampleCount > 0 && snapshot.UnreviewedSampleCount > 0)
        {
            return Create(
                "review",
                "Review all generated samples",
                $"Review every sample before building a dataset. {snapshot.UnreviewedSampleCount} samples still need a decision.",
                "Review samples");
        }

        if (snapshot.SampleCount > 0 && snapshot.UnreviewedSampleCount == 0 && snapshot.ReviewedSampleCount > 0 && !snapshot.HasDataset)
        {
            return Create("dataset", "Build dataset", "Create a training-ready dataset from reviewed and approved samples.", "Build dataset");
        }

        if (snapshot.SampleCount > 0 && snapshot.UnreviewedSampleCount == 0 && snapshot.ReviewedSampleCount == 0 && !snapshot.HasDataset)
        {
            return Create(
                "review",
                "No dataset-ready samples",
                "All samples were reviewed, but none were confirmed or corrected. Confirm at least one useful sample before building a dataset.",
                "Review samples");
        }

        if (snapshot.HasDataset && !snapshot.HasModel)
        {
            return Create("train", "Train classifier", "Train a local ML.NET intent classifier from your reviewed dataset.", "Train classifier");
        }

        if (snapshot.HasModel && !snapshot.HasEvaluation)
        {
            return Create("evaluation", "Open evaluation", "Review model metrics and the confusion matrix.", "Open evaluation");
        }

        if (snapshot.HasEvaluation && !snapshot.HasRecommendations)
        {
            return Create("recommendations", "Generate recommendations", "Turn model and review signals into improvement actions.", "View recommendations");
        }

        if (snapshot.HasRecommendations && !snapshot.HasReports)
        {
            return Create("reports", "Create reports", "Export offline HTML reports for review and audit.", "Create reports");
        }

        return Create("improve", "Continue improving your chatbot", "Review new conversations, refresh recommendations and export updated reports.", "Open reports");
    }

    private static ProjectDashboardAdvice Create(string key, string title, string description, string label)
    {
        return new ProjectDashboardAdvice
        {
            NextActionKey = key,
            Title = title,
            Description = description,
            ActionLabel = label
        };
    }
}
