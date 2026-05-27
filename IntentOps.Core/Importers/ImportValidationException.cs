namespace IntentOps.Core.Importers;

public sealed class ImportValidationException : Exception
{
    public ImportValidationException(string message)
        : base(message)
    {
    }
}
