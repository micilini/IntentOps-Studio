using System.Diagnostics;
using System.IO;
using System.Text.Json;
using IntentOps.Core.Datasets;
using IntentOps.Core.Importers;
using IntentOps.Core.Persistence;
using IntentOps.Core.Training;
using Microsoft.Data.Sqlite;

namespace IntentOps.App.Utilities;

public static class UserFacingExceptionMessage
{
    private const string DefaultFallbackMessage = "The operation could not be completed. Check the log for details.";

    public static string From(Exception exception, string? fallbackMessage = null)
    {
        ArgumentNullException.ThrowIfNull(exception);

        Debug.WriteLine(exception);

        return exception switch
        {
            OperationCanceledException => "Operation canceled.",
            ImportValidationException => ProductMessage(exception),
            InvalidBusinessProfileException => ProductMessage(exception),
            DuplicateDatasetPackageException => ProductMessage(exception),
            DuplicateModelPackageException => ProductMessage(exception),
            SqliteException { SqliteErrorCode: 26 } => "This encrypted project database could not be opened. Check the password and try again.",
            UnauthorizedAccessException => "Permission denied. Choose a file or folder you can access.",
            FileNotFoundException => "The selected file could not be found. Choose it again and try once more.",
            DirectoryNotFoundException => "The selected folder could not be found. Choose it again and try once more.",
            IOException => "Could not access the file. Make sure it is not open in another program.",
            JsonException => "The selected JSON file is invalid or unsupported.",
            NotSupportedException => "The selected file or path is not supported.",
            InvalidDataException => "The selected file is invalid or corrupted.",
            _ => string.IsNullOrWhiteSpace(fallbackMessage) ? DefaultFallbackMessage : fallbackMessage
        };
    }

    private static string ProductMessage(Exception value) => value.Message;
}
