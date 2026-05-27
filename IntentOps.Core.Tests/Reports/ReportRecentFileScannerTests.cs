using FluentAssertions;
using IntentOps.Contracts.Enums;
using IntentOps.Core.Reports;
using IntentOps.Core.Tests.TestInfrastructure;

namespace IntentOps.Core.Tests.Reports;

public sealed class ReportRecentFileScannerTests
{
    [Fact]
    public async Task ListRecentAsync_ignores_non_html_files()
    {
        using TempDirectoryFixture fixture = new();
        File.WriteAllText(Path.Combine(fixture.RootPath, "report.txt"), "x");

        var reports = await new ReportRecentFileScanner().ListRecentAsync(fixture.RootPath, CancellationToken.None);

        reports.Should().BeEmpty();
    }

    [Fact]
    public async Task ListRecentAsync_detects_kind_by_prefix()
    {
        using TempDirectoryFixture fixture = new();
        File.WriteAllText(Path.Combine(fixture.RootPath, "evaluation-2026-05-24-10-00.html"), "x");

        var reports = await new ReportRecentFileScanner().ListRecentAsync(fixture.RootPath, CancellationToken.None);

        reports[0].Kind.Should().Be(ReportKind.Evaluation);
    }

    [Fact]
    public async Task ListRecentAsync_limits_to_fifty()
    {
        using TempDirectoryFixture fixture = new();
        for (int i = 0; i < 60; i++)
        {
            File.WriteAllText(Path.Combine(fixture.RootPath, $"dataset-2026-05-24-10-{i:00}.html"), "x");
        }

        var reports = await new ReportRecentFileScanner().ListRecentAsync(fixture.RootPath, CancellationToken.None);

        reports.Should().HaveCount(50);
    }

    [Fact]
    public async Task ListRecentAsync_orders_by_last_write_desc()
    {
        using TempDirectoryFixture fixture = new();
        string first = Path.Combine(fixture.RootPath, "dataset-2026-05-24-10-00.html");
        string second = Path.Combine(fixture.RootPath, "recommendations-2026-05-24-10-01.html");
        File.WriteAllText(first, "x");
        File.WriteAllText(second, "x");
        File.SetLastWriteTimeUtc(first, DateTime.UtcNow.AddMinutes(-5));
        File.SetLastWriteTimeUtc(second, DateTime.UtcNow);

        var reports = await new ReportRecentFileScanner().ListRecentAsync(fixture.RootPath, CancellationToken.None);

        reports[0].FileName.Should().Be(Path.GetFileName(second));
    }
}
