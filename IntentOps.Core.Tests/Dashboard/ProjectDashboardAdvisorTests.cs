using FluentAssertions;
using IntentOps.Core.Dashboard;
using IntentOps.Core.Persistence;

namespace IntentOps.Core.Tests.Dashboard;

public sealed class ProjectDashboardAdvisorTests
{
    [Fact]
    public void Next_action_is_business_profile_when_profile_missing()
    {
        Advice(new ProjectDashboardSnapshot(), MissingProfile()).NextActionKey.Should().Be("business-profile");
    }

    [Fact]
    public void Next_action_is_import_when_profile_exists_without_imports()
    {
        Advice(new ProjectDashboardSnapshot(), ReadyProfile()).NextActionKey.Should().Be("import");
    }

    [Fact]
    public void Next_action_is_review_when_samples_pending()
    {
        Advice(new ProjectDashboardSnapshot { ImportCount = 1, ConversationCount = 1, MessageCount = 5, SampleCount = 5 }, ReadyProfile()).NextActionKey.Should().Be("review");
    }

    [Fact]
    public void Next_action_is_dataset_when_samples_reviewed()
    {
        Advice(new ProjectDashboardSnapshot { ImportCount = 1, ConversationCount = 1, MessageCount = 5, SampleCount = 5, ReviewedSampleCount = 3 }, ReadyProfile()).NextActionKey.Should().Be("dataset");
    }

    [Fact]
    public void Next_action_is_train_when_dataset_exists()
    {
        Advice(new ProjectDashboardSnapshot { ImportCount = 1, ConversationCount = 1, MessageCount = 5, SampleCount = 5, ReviewedSampleCount = 3, HasDataset = true }, ReadyProfile()).NextActionKey.Should().Be("train");
    }

    [Fact]
    public void Next_action_is_evaluation_when_model_exists_without_evaluation()
    {
        Advice(new ProjectDashboardSnapshot { ImportCount = 1, ConversationCount = 1, MessageCount = 5, SampleCount = 5, ReviewedSampleCount = 3, HasDataset = true, HasModel = true }, ReadyProfile()).NextActionKey.Should().Be("evaluation");
    }

    [Fact]
    public void Next_action_is_recommendations_when_evaluation_exists()
    {
        Advice(new ProjectDashboardSnapshot { ImportCount = 1, ConversationCount = 1, MessageCount = 5, SampleCount = 5, ReviewedSampleCount = 3, HasDataset = true, HasModel = true, HasEvaluation = true }, ReadyProfile()).NextActionKey.Should().Be("recommendations");
    }

    [Fact]
    public void Next_action_is_reports_when_recommendations_exist_without_reports()
    {
        Advice(new ProjectDashboardSnapshot { ImportCount = 1, ConversationCount = 1, MessageCount = 5, SampleCount = 5, ReviewedSampleCount = 3, HasDataset = true, HasModel = true, HasEvaluation = true, HasRecommendations = true }, ReadyProfile()).NextActionKey.Should().Be("reports");
    }

    [Fact]
    public void Next_action_is_business_profile_when_profile_exists_but_is_incomplete()
    {
        BusinessProfileReadiness readiness = new()
        {
            HasBusinessInfo = true,
            HasProducts = true,
            HasIntents = false,
            HasGlossary = false,
            HasRoutingRules = false,
            MissingParts = ["intents with examples", "glossary", "routing rules"]
        };

        ProjectDashboardAdvice advice = Advice(new ProjectDashboardSnapshot { HasBusinessProfile = true }, readiness);

        advice.NextActionKey.Should().Be("business-profile");
        advice.Description.Should().Contain("1 intent with an example");
    }

    private static ProjectDashboardAdvice Advice(ProjectDashboardSnapshot snapshot, BusinessProfileReadiness readiness)
    {
        return new ProjectDashboardAdvisor().GetAdvice(snapshot, readiness);
    }

    private static BusinessProfileReadiness ReadyProfile()
    {
        return new BusinessProfileReadiness
        {
            HasBusinessInfo = true,
            HasProducts = true,
            HasIntents = true,
            HasGlossary = true,
            HasRoutingRules = true,
            MissingParts = Array.Empty<string>()
        };
    }

    private static BusinessProfileReadiness MissingProfile()
    {
        return BusinessProfileReadiness.From(null);
    }
}
