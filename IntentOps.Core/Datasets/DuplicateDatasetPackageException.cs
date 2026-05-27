namespace IntentOps.Core.Datasets;

public sealed class DuplicateDatasetPackageException : InvalidOperationException
{
    public DuplicateDatasetPackageException(string existingDatasetId)
        : base($"This dataset has already been imported as '{existingDatasetId}'.")
    {
        ExistingDatasetId = existingDatasetId;
    }

    public string ExistingDatasetId { get; }
}
