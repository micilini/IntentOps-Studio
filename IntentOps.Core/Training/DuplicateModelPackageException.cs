namespace IntentOps.Core.Training;

public sealed class DuplicateModelPackageException : InvalidOperationException
{
    public DuplicateModelPackageException(string existingModelId)
        : base($"This model has already been imported as '{existingModelId}'.")
    {
        ExistingModelId = existingModelId;
    }

    public string ExistingModelId { get; }
}
