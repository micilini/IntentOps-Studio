using IntentOps.Contracts.Abstractions;
using IntentOps.Contracts.Enums;
using IntentOps.Contracts.Models;
using IntentOps.Core.Datasets;

namespace IntentOps.Core.Reports;

public sealed class HtmlReportRenderer : IReportRenderer
{
    private readonly IAppPathProvider paths;
    private readonly ReportDataRepository dataRepository;
    private readonly ReportTemplateProvider templateProvider;
    private readonly ReportFileNameBuilder fileNameBuilder;
    private readonly ImportAnalysisReportBuilder importAnalysisReportBuilder;
    private readonly DatasetReportBuilder datasetReportBuilder;
    private readonly EvaluationReportBuilder evaluationReportBuilder;
    private readonly RecommendationsReportBuilder recommendationsReportBuilder;
    private readonly ReportRecentFileScanner recentFileScanner;

    public HtmlReportRenderer(
        IAppPathProvider paths,
        ReportDataRepository dataRepository,
        ReportTemplateProvider templateProvider,
        ReportFileNameBuilder fileNameBuilder,
        ImportAnalysisReportBuilder importAnalysisReportBuilder,
        DatasetReportBuilder datasetReportBuilder,
        EvaluationReportBuilder evaluationReportBuilder,
        RecommendationsReportBuilder recommendationsReportBuilder,
        ReportRecentFileScanner recentFileScanner)
    {
        this.paths = paths;
        this.dataRepository = dataRepository;
        this.templateProvider = templateProvider;
        this.fileNameBuilder = fileNameBuilder;
        this.importAnalysisReportBuilder = importAnalysisReportBuilder;
        this.datasetReportBuilder = datasetReportBuilder;
        this.evaluationReportBuilder = evaluationReportBuilder;
        this.recommendationsReportBuilder = recommendationsReportBuilder;
        this.recentFileScanner = recentFileScanner;
    }

    public async Task<ReportGenerationResult> RenderImportAnalysisAsync(string projectId, CancellationToken ct)
    {
        var data = await dataRepository.LoadImportAnalysisAsync(projectId, ct);
        return await WriteAsync(projectId, ReportKind.ImportAnalysis, "Import Analysis", $"Project {data.ProjectName}", importAnalysisReportBuilder.Build(data), ct);
    }

    public async Task<ReportGenerationResult> RenderDatasetAsync(string projectId, CancellationToken ct)
    {
        var data = await dataRepository.LoadDatasetAsync(projectId, ct);
        return await WriteAsync(projectId, ReportKind.Dataset, "Dataset Summary", $"Project {data.ProjectName}", datasetReportBuilder.Build(data), ct);
    }

    public Task<ReportGenerationResult> RenderEvaluationAsync(string projectId, CancellationToken ct)
    {
        return RenderEvaluationAsync(projectId, null, ct);
    }

    public async Task<ReportGenerationResult> RenderEvaluationAsync(string projectId, string? modelId, CancellationToken ct)
    {
        var data = await dataRepository.LoadEvaluationAsync(projectId, modelId, ct);
        return await WriteAsync(projectId, ReportKind.Evaluation, "Model Evaluation", $"Project {data.ProjectName}", evaluationReportBuilder.Build(data), ct);
    }

    public Task<ReportGenerationResult> RenderRecommendationsAsync(string projectId, BusinessProfile profile, CancellationToken ct)
    {
        return RenderRecommendationsAsync(projectId, profile, null, ct);
    }

    public async Task<ReportGenerationResult> RenderRecommendationsAsync(string projectId, BusinessProfile profile, string? modelId, CancellationToken ct)
    {
        var data = await dataRepository.LoadRecommendationsAsync(projectId, profile, modelId, ct);
        return await WriteAsync(projectId, ReportKind.Recommendations, "Recommendations and Gaps", $"Project {data.ProjectName}", recommendationsReportBuilder.Build(data), ct);
    }

    public Task<IReadOnlyList<ReportGenerationResult>> ListRecentAsync(string projectId, CancellationToken ct)
    {
        return recentFileScanner.ListRecentAsync(paths.GetProjectReportsDirectory(projectId), ct);
    }

    private async Task<ReportGenerationResult> WriteAsync(string projectId, ReportKind kind, string title, string subtitle, string bodyHtml, CancellationToken ct)
    {
        DateTimeOffset createdAt = DateTimeOffset.UtcNow;
        string reportsDirectory = paths.GetProjectReportsDirectory(projectId);
        string fileName = fileNameBuilder.Build(kind, createdAt);
        string filePath = Path.Combine(reportsDirectory, fileName);
        string html = templateProvider.BuildDocument(title, subtitle, bodyHtml, createdAt);
        await AtomicFileWriter.WriteTextAsync(filePath, html, ct);
        FileInfo file = new(filePath);
        return new ReportGenerationResult
        {
            Kind = kind,
            FilePath = filePath,
            FileName = fileName,
            CreatedAt = createdAt,
            SizeBytes = file.Length
        };
    }
}
