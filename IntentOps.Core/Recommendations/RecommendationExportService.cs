using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using IntentOps.Contracts.Abstractions;
using IntentOps.Contracts.Models;
using IntentOps.Core.Datasets;

namespace IntentOps.Core.Recommendations;

public sealed class RecommendationExportService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly IAppPathProvider paths;

    public RecommendationExportService(IAppPathProvider paths)
    {
        this.paths = paths;
    }

    public Task<string> ExportRecommendationsAsync(string projectId, RecommendationsReport report, CancellationToken ct)
    {
        string filePath = Path.Combine(paths.GetProjectRecommendationsDirectory(projectId), $"recommendations-{DateTimeOffset.UtcNow.ToString("yyyy-MM-dd-HH-mm", CultureInfo.InvariantCulture)}.json");
        return ExportAsync(filePath, report, ct);
    }

    public Task<string> ExportGapsAsync(string projectId, GapsReport report, CancellationToken ct)
    {
        string filePath = Path.Combine(paths.GetProjectGapsDirectory(projectId), $"gaps-{DateTimeOffset.UtcNow.ToString("yyyy-MM-dd-HH-mm", CultureInfo.InvariantCulture)}.json");
        return ExportAsync(filePath, report, ct);
    }

    public Task<string> ExportRecommendationsToFileAsync(string filePath, RecommendationsReport report, CancellationToken ct)
    {
        return ExportAsync(filePath, report, ct);
    }

    public Task<string> ExportGapsToFileAsync(string filePath, GapsReport report, CancellationToken ct)
    {
        return ExportAsync(filePath, report, ct);
    }

    private static async Task<string> ExportAsync<T>(string filePath, T report, CancellationToken ct)
    {
        string json = JsonSerializer.Serialize(report, JsonOptions);
        await AtomicFileWriter.WriteTextAsync(filePath, json, ct);
        return filePath;
    }
}
