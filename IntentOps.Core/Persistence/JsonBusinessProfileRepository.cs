using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using IntentOps.Contracts.Abstractions;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Schemas;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace IntentOps.Core.Persistence;

public sealed class JsonBusinessProfileRepository : IBusinessProfileRepository
{
    private const long MaxBusinessProfileFileSizeBytes = 50L * 1024L * 1024L;

    private static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    private static JsonSerializerOptions CreateJsonOptions()
    {
        JsonSerializerOptions options = new()
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: true));
        return options;
    }

    private readonly IAppPathProvider paths;
    private readonly ILogger<JsonBusinessProfileRepository> logger;

    public JsonBusinessProfileRepository(
        IAppPathProvider paths,
        ILogger<JsonBusinessProfileRepository>? logger = null)
    {
        this.paths = paths;
        this.logger = logger ?? NullLogger<JsonBusinessProfileRepository>.Instance;
    }

    public async Task<BusinessProfile?> LoadAsync(string projectId, CancellationToken ct)
    {
        string filePath = paths.GetProjectBusinessProfilePath(projectId);
        if (!File.Exists(filePath))
        {
            logger.LogInformation("Business profile does not exist for project {ProjectId}.", projectId);
            return null;
        }

        BusinessProfile profile = await ReadProfileAsync(filePath, ct);
        ValidateProfile(profile);
        return profile;
    }

    public async Task SaveAsync(string projectId, BusinessProfile profile, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(projectId))
        {
            throw new ArgumentException("Project id is required.", nameof(projectId));
        }

        ValidateProfile(profile);
        Directory.CreateDirectory(paths.GetProjectDirectory(projectId));
        await WriteProfileAsync(paths.GetProjectBusinessProfilePath(projectId), profile, ct);
        logger.LogInformation("Saved business profile for project {ProjectId}.", projectId);
    }

    public async Task<BusinessProfile> ImportFromFileAsync(string filePath, CancellationToken ct)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException("Business profile file was not found.", filePath);
        }

        logger.LogInformation("Importing business profile from file {FileName}.", Path.GetFileName(filePath));
        BusinessProfile profile = await ReadProfileAsync(filePath, ct);
        ValidateProfile(profile);
        return profile;
    }

    public async Task ExportToFileAsync(BusinessProfile profile, string filePath, CancellationToken ct)
    {
        ValidateProfile(profile);
        await WriteProfileAsync(filePath, profile, ct);
        logger.LogInformation("Exported business profile to file {FileName}.", Path.GetFileName(filePath));
    }

    private async Task<BusinessProfile> ReadProfileAsync(string filePath, CancellationToken ct)
    {
        try
        {
            FileInfo fileInfo = new(filePath);
            if (fileInfo.Length > MaxBusinessProfileFileSizeBytes)
            {
                throw new InvalidBusinessProfileException("Business profile file is too large. The maximum supported size is 50 MB.");
            }

            await using FileStream stream = File.OpenRead(filePath);
            BusinessProfile? profile = await JsonSerializer.DeserializeAsync<BusinessProfile>(stream, JsonOptions, ct);
            return profile ?? throw new InvalidBusinessProfileException("Business profile file is empty.");
        }
        catch (InvalidBusinessProfileException)
        {
            throw;
        }
        catch (JsonException exception)
        {
            logger.LogWarning(exception, "Business profile JSON is invalid. File: {FileName}.", Path.GetFileName(filePath));
            string message = string.IsNullOrWhiteSpace(exception.Path)
                ? "Business profile JSON is invalid."
                : $"Business profile JSON is invalid near '{exception.Path}'.";

            throw new InvalidBusinessProfileException(message, exception);
        }
        catch (NotSupportedException exception)
        {
            logger.LogWarning(exception, "Business profile JSON is not supported. File: {FileName}.", Path.GetFileName(filePath));
            throw new InvalidBusinessProfileException("Business profile JSON is not supported.", exception);
        }
    }

    private async Task WriteProfileAsync(string filePath, BusinessProfile profile, CancellationToken ct)
    {
        string? directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        string tempPath = $"{filePath}.tmp";

        try
        {
            await using (FileStream stream = File.Create(tempPath))
            {
                await JsonSerializer.SerializeAsync(stream, profile, JsonOptions, ct);
            }

            File.Move(tempPath, filePath, true);
        }
        finally
        {
            TryDeleteTempFile(tempPath);
        }
    }

    private void TryDeleteTempFile(string tempPath)
    {
        try
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
        catch (IOException exception)
        {
            logger.LogWarning(exception, "Failed to delete temporary business profile file {FileName}.", Path.GetFileName(tempPath));
        }
        catch (UnauthorizedAccessException exception)
        {
            logger.LogWarning(exception, "Access denied while deleting temporary business profile file {FileName}.", Path.GetFileName(tempPath));
        }
    }

    private static void ValidateProfile(BusinessProfile? profile)
    {
        if (profile is null)
        {
            throw new InvalidBusinessProfileException("Business profile is required.");
        }

        if (!string.Equals(profile.Format, SchemaFormats.BusinessProfile, StringComparison.Ordinal))
        {
            throw new InvalidBusinessProfileException("Business profile format is invalid.");
        }

        if (!IsSupportedBusinessProfileVersion(profile.Version))
        {
            throw new InvalidBusinessProfileException("Business profile version is not supported.");
        }

        if (profile.Business is null)
        {
            throw new InvalidBusinessProfileException("Business information is required.");
        }

        if (string.IsNullOrWhiteSpace(profile.Business.Id))
        {
            throw new InvalidBusinessProfileException("Business id is required.");
        }

        if (string.IsNullOrWhiteSpace(profile.Business.Name))
        {
            throw new InvalidBusinessProfileException("Business name is required.");
        }

        if (string.IsNullOrWhiteSpace(profile.Business.Industry))
        {
            throw new InvalidBusinessProfileException("Business industry is required.");
        }

        if (string.IsNullOrWhiteSpace(profile.Business.Language))
        {
            throw new InvalidBusinessProfileException("Business language is required.");
        }
    }

    private static bool IsSupportedBusinessProfileVersion(string? version)
    {
        return !string.IsNullOrWhiteSpace(version)
            && version.StartsWith("1.", StringComparison.Ordinal);
    }
}
