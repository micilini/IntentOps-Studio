using System.Text.Json;
using FluentAssertions;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Schemas;
using IntentOps.Core.Recommendations;
using IntentOps.Core.Tests.TestInfrastructure;
using IntentOps.Core.Persistence;

namespace IntentOps.Core.Tests.Recommendations;

public sealed class RecommendationExportServiceTests
{
    [Fact]
    public async Task Exports_recommendations_json_with_official_schema()
    {
        using TempDirectoryFixture fixture = new();
        RecommendationExportService service = new(new LocalAppDataPathProvider(fixture.RootPath));

        string path = await service.ExportRecommendationsAsync("project-a", CreateRecommendationsReport(), CancellationToken.None);

        using JsonDocument document = JsonDocument.Parse(await File.ReadAllTextAsync(path));
        document.RootElement.GetProperty("format").GetString().Should().Be(SchemaFormats.Recommendations);
    }

    [Fact]
    public async Task Exports_gaps_json_with_official_schema()
    {
        using TempDirectoryFixture fixture = new();
        RecommendationExportService service = new(new LocalAppDataPathProvider(fixture.RootPath));

        string path = await service.ExportGapsAsync("project-a", CreateGapsReport(), CancellationToken.None);

        using JsonDocument document = JsonDocument.Parse(await File.ReadAllTextAsync(path));
        document.RootElement.GetProperty("format").GetString().Should().Be(SchemaFormats.Gaps);
    }

    [Fact]
    public async Task Exports_recommendations_to_explicit_path()
    {
        using TempDirectoryFixture fixture = new();
        RecommendationExportService service = new(new LocalAppDataPathProvider(fixture.RootPath));
        string exportPath = Path.Combine(fixture.RootPath, "custom", "my-recommendations.json");

        string path = await service.ExportRecommendationsToFileAsync(exportPath, CreateRecommendationsReport(), CancellationToken.None);

        path.Should().Be(exportPath);
        File.Exists(exportPath).Should().BeTrue();

        using JsonDocument document = JsonDocument.Parse(await File.ReadAllTextAsync(exportPath));
        document.RootElement.GetProperty("format").GetString().Should().Be(SchemaFormats.Recommendations);
    }

    [Fact]
    public async Task Exports_gaps_to_explicit_path()
    {
        using TempDirectoryFixture fixture = new();
        RecommendationExportService service = new(new LocalAppDataPathProvider(fixture.RootPath));
        string exportPath = Path.Combine(fixture.RootPath, "custom", "my-gaps.json");

        string path = await service.ExportGapsToFileAsync(exportPath, CreateGapsReport(), CancellationToken.None);

        path.Should().Be(exportPath);
        File.Exists(exportPath).Should().BeTrue();

        using JsonDocument document = JsonDocument.Parse(await File.ReadAllTextAsync(exportPath));
        document.RootElement.GetProperty("format").GetString().Should().Be(SchemaFormats.Gaps);
    }

    [Fact]
    public async Task Creates_target_directories_when_missing()
    {
        using TempDirectoryFixture fixture = new();
        LocalAppDataPathProvider paths = new(fixture.RootPath);
        RecommendationExportService service = new(paths);

        await service.ExportRecommendationsAsync("project-a", CreateRecommendationsReport(), CancellationToken.None);
        await service.ExportGapsAsync("project-a", CreateGapsReport(), CancellationToken.None);

        Directory.Exists(paths.GetProjectRecommendationsDirectory("project-a")).Should().BeTrue();
        Directory.Exists(paths.GetProjectGapsDirectory("project-a")).Should().BeTrue();
    }

    [Fact]
    public async Task Uses_atomic_write_without_leaving_tmp_file()
    {
        using TempDirectoryFixture fixture = new();
        LocalAppDataPathProvider paths = new(fixture.RootPath);
        RecommendationExportService service = new(paths);

        await service.ExportRecommendationsAsync("project-a", CreateRecommendationsReport(), CancellationToken.None);

        Directory.EnumerateFiles(paths.GetProjectRecommendationsDirectory("project-a"), "*.tmp").Should().BeEmpty();
    }

    [Fact]
    public async Task Preserves_accented_characters()
    {
        using TempDirectoryFixture fixture = new();
        RecommendationExportService service = new(new LocalAppDataPathProvider(fixture.RootPath));

        string path = await service.ExportRecommendationsAsync("project-a", CreateRecommendationsReport(), CancellationToken.None);

        string json = await File.ReadAllTextAsync(path);
        json.Should().Contain("cobrança");
    }

    private static RecommendationsReport CreateRecommendationsReport()
    {
        return new RecommendationsReport
        {
            Format = SchemaFormats.Recommendations,
            Version = SchemaFormats.RecommendationsVersion,
            ProjectId = "project-a",
            ProjectName = "Projeto",
            Recommendations =
            [
                new RecommendationEntry
                {
                    Id = "rec_billing",
                    Type = IntentOps.Contracts.Enums.RecommendationType.ImproveIntent,
                    Severity = IntentOps.Contracts.Enums.RecommendationSeverity.High,
                    Title = "Melhorar cobrança",
                    Reason = "F1 baixo para cobrança",
                    SuggestedAction = "Adicionar exemplos.",
                    EvidenceCount = 2
                }
            ]
        };
    }

    private static GapsReport CreateGapsReport()
    {
        return new GapsReport
        {
            Format = SchemaFormats.Gaps,
            Version = SchemaFormats.GapsVersion,
            ProjectId = "project-a",
            ProjectName = "Projeto",
            UnknownSamples =
            [
                new GapEntry { Text = "não reconhecido", Reason = "Marked as unknown during human review." }
            ]
        };
    }
}
