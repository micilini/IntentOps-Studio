using FluentAssertions;
using IntentOps.Contracts.Models;
using IntentOps.Core.Persistence;
using IntentOps.Core.Tests.TestInfrastructure;

namespace IntentOps.Core.Tests.Persistence;

public sealed class JsonSettingsRepositoryTests
{
    [Fact]
    public async Task Creates_default_settings_when_missing()
    {
        using TempDirectoryFixture fixture = new();
        JsonSettingsRepository repository = CreateRepository(fixture, out _);

        UserSettings settings = await repository.LoadAsync(CancellationToken.None);

        settings.PreferredLanguage.Should().Be("en-US");
        settings.RecentProjectsLimit.Should().Be(10);
        settings.TrainTestSplit.Should().Be(0.2);
        settings.RandomSeed.Should().Be(42);
    }

    [Fact]
    public async Task Loads_existing_settings()
    {
        using TempDirectoryFixture fixture = new();
        JsonSettingsRepository repository = CreateRepository(fixture, out LocalAppDataPathProvider provider);
        UserSettings saved = new()
        {
            PreferredLanguage = "pt-BR",
            RecentProjectsLimit = 7,
            LastOpenedProjectId = "project-a",
            EnableDebugLogging = false
        };

        await repository.SaveAsync(saved, CancellationToken.None);
        UserSettings loaded = await new JsonSettingsRepository(provider).LoadAsync(CancellationToken.None);

        loaded.PreferredLanguage.Should().Be("pt-BR");
        loaded.RecentProjectsLimit.Should().Be(7);
        loaded.LastOpenedProjectId.Should().Be("project-a");
        loaded.EnableDebugLogging.Should().BeFalse();
    }

    [Fact]
    public async Task Normalizes_invalid_train_test_split()
    {
        UserSettings settings = await SaveAndLoadInvalidAsync(new UserSettings { TrainTestSplit = 2 });

        settings.TrainTestSplit.Should().Be(0.5);
    }

    [Fact]
    public async Task Normalizes_invalid_random_seed()
    {
        UserSettings settings = await SaveAndLoadInvalidAsync(new UserSettings { RandomSeed = 0 });

        settings.RandomSeed.Should().Be(42);
    }

    [Fact]
    public async Task Normalizes_invalid_minimum_useful_message_length()
    {
        UserSettings settings = await SaveAndLoadInvalidAsync(new UserSettings { MinimumUsefulMessageLength = 99 });

        settings.MinimumUsefulMessageLength.Should().Be(50);
    }

    [Fact]
    public async Task Normalizes_invalid_minimum_samples_per_intent()
    {
        UserSettings settings = await SaveAndLoadInvalidAsync(new UserSettings { MinimumSamplesPerIntent = 200 });

        settings.MinimumSamplesPerIntent.Should().Be(100);
    }

    [Fact]
    public async Task Saves_enable_debug_logging_to_logging_enabled_for_compatibility()
    {
        using TempDirectoryFixture fixture = new();
        JsonSettingsRepository repository = CreateRepository(fixture, out _);

        await repository.SaveAsync(new UserSettings { EnableDebugLogging = false, LoggingEnabled = true }, CancellationToken.None);
        UserSettings loaded = await repository.LoadAsync(CancellationToken.None);

        loaded.LoggingEnabled.Should().BeFalse();
    }

    [Fact]
    public async Task LoadAsync_returns_defaults_when_file_is_corrupt()
    {
        using TempDirectoryFixture fixture = new();
        LocalAppDataPathProvider provider = new(fixture.RootPath);
        provider.EnsureDirectories();
        await File.WriteAllTextAsync(provider.SettingsFilePath, "{ invalid json", CancellationToken.None);
        JsonSettingsRepository repository = new(provider);

        UserSettings settings = await repository.LoadAsync(CancellationToken.None);

        settings.PreferredLanguage.Should().Be("en-US");
    }

    private static JsonSettingsRepository CreateRepository(TempDirectoryFixture fixture, out LocalAppDataPathProvider provider)
    {
        provider = new LocalAppDataPathProvider(fixture.RootPath);
        return new JsonSettingsRepository(provider);
    }

    private static async Task<UserSettings> SaveAndLoadInvalidAsync(UserSettings settings)
    {
        using TempDirectoryFixture fixture = new();
        JsonSettingsRepository repository = CreateRepository(fixture, out _);
        await repository.SaveAsync(settings, CancellationToken.None);
        return await repository.LoadAsync(CancellationToken.None);
    }
}
