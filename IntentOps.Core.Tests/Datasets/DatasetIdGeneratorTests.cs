using FluentAssertions;
using IntentOps.Core.Datasets;
using IntentOps.Core.Persistence;
using IntentOps.Core.Tests.TestInfrastructure;

namespace IntentOps.Core.Tests.Datasets;

public sealed class DatasetIdGeneratorTests
{
    [Fact]
    public void Generate_uses_automatic_name_when_requested_name_is_empty()
    {
        using TempDirectoryFixture fixture = new();
        LocalAppDataPathProvider paths = new(fixture.RootPath);
        DatasetIdGenerator generator = new(paths);

        string id = generator.Generate("project_1", "");

        id.Should().StartWith($"dataset_{DateTimeOffset.UtcNow:yyyy_MM_dd}_");
        id.Should().EndWith("_001");
    }

    [Fact]
    public void Generate_uses_safe_requested_name()
    {
        using TempDirectoryFixture fixture = new();
        LocalAppDataPathProvider paths = new(fixture.RootPath);
        DatasetIdGenerator generator = new(paths);

        string id = generator.Generate("project_1", "Olyng QA inicial");

        id.Should().Be("olyng_qa_inicial");
    }

    [Fact]
    public void Generate_adds_sequence_when_requested_name_already_exists()
    {
        using TempDirectoryFixture fixture = new();
        LocalAppDataPathProvider paths = new(fixture.RootPath);
        string directory = paths.GetProjectDatasetsDirectory("project_1");
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, "olyng_qa_inicial.json"), "{}");
        File.WriteAllText(Path.Combine(directory, "olyng_qa_inicial_001.csv"), "");
        DatasetIdGenerator generator = new(paths);

        string id = generator.Generate("project_1", "Olyng QA inicial");

        id.Should().Be("olyng_qa_inicial_002");
    }
}
