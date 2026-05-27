using System.IO.Compression;
using System.Text.Json;
using IntentOps.Contracts.Schemas;

namespace IntentOps.Core.Packaging;

public sealed class ZipPackageInspector
{
    private const string DatasetManifest = "dataset-package.manifest.json";
    private const string ModelPackageManifest = "model-package.manifest.json";
    private const string ProjectBackupManifest = "project-backup.manifest.json";

    public PackageKind Inspect(string filePath)
    {
        if (!File.Exists(filePath))
        {
            return PackageKind.Unknown;
        }

        try
        {
            using ZipArchive archive = ZipFile.OpenRead(filePath);

            if (archive.GetEntry(ProjectBackupManifest) is not null)
            {
                return PackageKind.ProjectBackup;
            }

            if (archive.GetEntry(DatasetManifest) is not null)
            {
                return PackageKind.DatasetPackage;
            }

            if (archive.GetEntry(ModelPackageManifest) is not null)
            {
                return PackageKind.ModelPackage;
            }

            return LooksLikeLegacyModelPackage(archive) ? PackageKind.ModelPackage : PackageKind.Unknown;
        }
        catch
        {
            return PackageKind.Unknown;
        }
    }

    private static bool LooksLikeLegacyModelPackage(ZipArchive archive)
    {
        bool hasModelZip = archive.Entries.Any(entry =>
            entry.FullName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase));

        if (!hasModelZip)
        {
            return false;
        }

        foreach (ZipArchiveEntry entry in archive.Entries.Where(entry =>
                     entry.FullName.EndsWith(".manifest.json", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                using Stream stream = entry.Open();
                using JsonDocument document = JsonDocument.Parse(stream);

                if (document.RootElement.TryGetProperty("format", out JsonElement format)
                    && string.Equals(format.GetString(), SchemaFormats.ModelManifest, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            catch
            {
                continue;
            }
        }

        return false;
    }
}
