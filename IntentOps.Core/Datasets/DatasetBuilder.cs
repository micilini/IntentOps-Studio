using System.Globalization;
using IntentOps.Contracts.Abstractions;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Options;
using IntentOps.Contracts.Schemas;
using IntentOps.Core.Persistence;
using Microsoft.Data.Sqlite;

namespace IntentOps.Core.Datasets;

public sealed class DatasetBuilder : IDatasetBuilder
{
    private const string LowSamplesWarningCode = "intent_low_sample_count";

    private readonly IAppPathProvider paths;
    private readonly DatasetIdGenerator idGenerator;
    private readonly ProjectDatabaseFactory databaseFactory;

    public DatasetBuilder(IAppPathProvider paths, DatasetIdGenerator idGenerator, ProjectDatabaseFactory databaseFactory)
    {
        this.paths = paths;
        this.idGenerator = idGenerator;
        this.databaseFactory = databaseFactory;
    }

    public IReadOnlyList<DatasetBuildWarning> LastWarnings { get; private set; } = Array.Empty<DatasetBuildWarning>();

    public async Task<IntentDataset> BuildAsync(string projectId, BusinessProfile profile, DatasetBuildOptions options, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(projectId))
        {
            throw new ArgumentException("Project id is required.", nameof(projectId));
        }

        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(options);

        Directory.CreateDirectory(paths.GetProjectDatasetsDirectory(projectId));
        List<IntentDatasetSample> samples = await LoadReviewedSamplesAsync(projectId, ct);
        samples = Deduplicate(samples);
        List<DatasetBuildWarning> warnings = new();
        samples = ApplyMinimum(samples, options, warnings);
        samples = ApplyBalance(samples, options);
        LastWarnings = warnings;

        string? requestedName = ClampText(options.DatasetName, 30);
        string? requestedNotes = ClampText(options.Notes, 200);
        string datasetId = idGenerator.Generate(projectId, requestedName);
        string? displayName = string.IsNullOrWhiteSpace(requestedName)
            ? datasetId
            : requestedName;

        return new IntentDataset
        {
            Format = SchemaFormats.IntentDataset,
            Version = SchemaFormats.IntentDatasetVersion,
            BusinessProfileId = profile.Business.Id,
            DatasetId = datasetId,
            DisplayName = displayName,
            CreatedAt = DateTimeOffset.UtcNow,
            Notes = requestedNotes,
            Language = profile.Business.Language,
            Samples = samples
        };
    }

    private async Task<List<IntentDatasetSample>> LoadReviewedSamplesAsync(string projectId, CancellationToken ct)
    {
        SqliteProjectDatabase database = databaseFactory.Create(projectId);
        await using SqliteConnection connection = database.OpenConnection();
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            SELECT s.text, s.confirmed_intent, m.conversation_id
            FROM samples s
            INNER JOIN messages m ON m.id = s.message_id
            WHERE s.reviewed_by_human = 1
              AND s.review_action IN ('confirmed', 'corrected')
              AND s.confirmed_intent IS NOT NULL
              AND s.confirmed_intent <> ''
            ORDER BY s.id;
            """;

        List<IntentDatasetSample> samples = new();
        await using SqliteDataReader reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            samples.Add(new IntentDatasetSample
            {
                Text = reader.GetString(0),
                Intent = reader.GetString(1),
                SourceConversationId = reader.GetString(2),
                ReviewedByHuman = true
            });
        }

        return samples;
    }

    private static List<IntentDatasetSample> Deduplicate(IEnumerable<IntentDatasetSample> samples)
    {
        HashSet<string> seen = new(StringComparer.Ordinal);
        List<IntentDatasetSample> result = new();
        foreach (IntentDatasetSample sample in samples)
        {
            string key = $"{sample.Text}\u001F{sample.Intent}";
            if (seen.Add(key))
            {
                result.Add(sample);
            }
        }

        return result;
    }

    private static List<IntentDatasetSample> ApplyMinimum(List<IntentDatasetSample> samples, DatasetBuildOptions options, ICollection<DatasetBuildWarning> warnings)
    {
        if (options.MinExamplesPerIntent <= 0)
        {
            return samples;
        }

        HashSet<string> dropped = new(StringComparer.Ordinal);
        foreach (IGrouping<string, IntentDatasetSample> group in samples.GroupBy(sample => sample.Intent, StringComparer.Ordinal))
        {
            if (group.Count() < options.MinExamplesPerIntent)
            {
                warnings.Add(new DatasetBuildWarning
                {
                    Code = LowSamplesWarningCode,
                    IntentId = group.Key,
                    Message = string.Format(CultureInfo.InvariantCulture, "Intent {0} has {1} samples, below the configured minimum of {2}.", group.Key, group.Count(), options.MinExamplesPerIntent)
                });
                if (options.DropIntentsBelowMinimum)
                {
                    dropped.Add(group.Key);
                }
            }
        }

        return dropped.Count == 0 ? samples : samples.Where(sample => !dropped.Contains(sample.Intent)).ToList();
    }

    private static List<IntentDatasetSample> ApplyBalance(List<IntentDatasetSample> samples, DatasetBuildOptions options)
    {
        if (!options.BalanceClasses || samples.Count == 0)
        {
            return samples;
        }

        int limit = options.MaxSamplesPerIntent ?? samples.GroupBy(sample => sample.Intent, StringComparer.Ordinal).Min(group => group.Count());
        if (limit <= 0)
        {
            return samples;
        }

        return samples
            .GroupBy(sample => sample.Intent, StringComparer.Ordinal)
            .OrderBy(group => group.Key, StringComparer.Ordinal)
            .SelectMany(group => group.Take(limit))
            .ToList();
    }

    private static string? ClampText(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        string trimmed = value.Trim();
        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
    }
}
