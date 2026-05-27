namespace IntentOps.Core.Persistence;

public sealed class InvalidBusinessProfileException : Exception
{
    public InvalidBusinessProfileException(string message)
        : base(message)
    {
    }

    public InvalidBusinessProfileException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
