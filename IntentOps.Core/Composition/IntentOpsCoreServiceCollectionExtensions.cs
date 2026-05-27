using IntentOps.Contracts.Abstractions;
using IntentOps.Core.Detection;
using IntentOps.Core.Datasets;
using IntentOps.Core.Dashboard;
using IntentOps.Core.Importers;
using IntentOps.Core.Evaluation;
using IntentOps.Core.Normalization;
using IntentOps.Core.Packaging;
using IntentOps.Core.Persistence;
using IntentOps.Core.Recommendations;
using IntentOps.Core.Reports;
using IntentOps.Core.Training;
using Microsoft.Extensions.DependencyInjection;

namespace IntentOps.Core.Composition;

public static class IntentOpsCoreServiceCollectionExtensions
{
    public static IServiceCollection AddIntentOpsCore(this IServiceCollection services)
    {
        services.AddSingleton<IAppPathProvider, LocalAppDataPathProvider>();
        services.AddSingleton<ProjectDatabaseEncryptionService>();
        services.AddSingleton<InMemoryProjectDatabaseSecretStore>();
        services.AddSingleton<IProjectDatabaseSecretStore>(sp => sp.GetRequiredService<InMemoryProjectDatabaseSecretStore>());
        services.AddSingleton<IProjectDatabaseSecretProvider>(sp => sp.GetRequiredService<InMemoryProjectDatabaseSecretStore>());
        services.AddSingleton<ProjectDatabaseFactory>();
        services.AddSingleton<ISettingsRepository, JsonSettingsRepository>();
        services.AddSingleton<IBusinessProfileRepository, JsonBusinessProfileRepository>();
        services.AddSingleton<RecentProjectsRepository>();
        services.AddSingleton<ProjectRepository>();
        services.AddSingleton<ProjectBackupService>();
        services.AddSingleton<ZipPackageInspector>();
        services.AddSingleton<ProjectDashboardRepository>();
        services.AddSingleton<ProjectDashboardAdvisor>();
        services.AddSingleton<ImportSourceDetector>();
        services.AddSingleton<JsonConversationImporter>();
        services.AddSingleton<CsvConversationImporter>();
        services.AddSingleton<ConversationImportPreviewService>();
        services.AddSingleton<IConversationImportService, ConversationImportService>();
        services.AddSingleton<IConversationNormalizer, ConversationNormalizer>();
        services.AddSingleton<IUsefulMessageFilter, UsefulMessageFilter>();
        services.AddSingleton<RuleBasedIntentDetector>();
        services.AddSingleton<SimilarityBasedIntentDetector>();
        services.AddSingleton<IIntentDetector, CompositeIntentDetector>();
        services.AddSingleton<SampleGenerationService>();
        services.AddSingleton<SampleRepository>();
        services.AddSingleton<IDatasetBuilder, DatasetBuilder>();
        services.AddSingleton<DatasetIdGenerator>();
        services.AddSingleton<DatasetHistoryRepository>();
        services.AddSingleton<DatasetPackageService>();
        services.AddSingleton<DatasetBuildAnalyzer>();
        services.AddSingleton<IntentDatasetJsonExporter>();
        services.AddSingleton<IntentDatasetJsonlExporter>();
        services.AddSingleton<IntentDatasetCsvExporter>();
        services.AddSingleton<TrainingDatasetValidator>();
        services.AddSingleton<ModelIdGenerator>();
        services.AddSingleton<IModelManifestWriter, ModelManifestWriter>();
        services.AddSingleton<ModelHistoryRepository>();
        services.AddSingleton<ModelPackageExporter>();
        services.AddSingleton<IIntentClassifierTrainer, MlNetIntentClassifierTrainer>();
        services.AddSingleton<ConfusionMatrixBuilder>();
        services.AddSingleton<PerIntentMetricsCalculator>();
        services.AddSingleton<EvaluationSummaryBuilder>();
        services.AddSingleton<EvaluationIdGenerator>();
        services.AddSingleton<EvaluationRepository>();
        services.AddSingleton<IIntentClassifierEvaluator, MlNetIntentClassifierEvaluator>();
        services.AddSingleton<RecommendationTextAnalyzer>();
        services.AddSingleton<RecommendationIdGenerator>();
        services.AddSingleton<GapDetector>();
        services.AddSingleton<WeakIntentDetector>();
        services.AddSingleton<HandoffCandidateDetector>();
        services.AddSingleton<GlossarySuggestionDetector>();
        services.AddSingleton<IRecommendationsEngine, RecommendationsEngine>();
        services.AddSingleton<RecommendationExportService>();
        services.AddSingleton<ReportDataRepository>();
        services.AddSingleton<ReportTemplateProvider>();
        services.AddSingleton<ReportFileNameBuilder>();
        services.AddSingleton<ImportAnalysisReportBuilder>();
        services.AddSingleton<DatasetReportBuilder>();
        services.AddSingleton<EvaluationReportBuilder>();
        services.AddSingleton<RecommendationsReportBuilder>();
        services.AddSingleton<ReportRecentFileScanner>();
        services.AddSingleton<IReportRenderer, HtmlReportRenderer>();

        return services;
    }
}
