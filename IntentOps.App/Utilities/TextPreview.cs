namespace IntentOps.App.Utilities;

public static class TextPreview
{
    public static string Ellipsize(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        string trimmed = value.Trim();
        if (trimmed.Length <= maxLength)
        {
            return trimmed;
        }

        if (maxLength <= 3)
        {
            return trimmed[..maxLength];
        }

        return $"{trimmed[..(maxLength - 3)]}...";
    }

    public static string? Clamp(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        string trimmed = value.Trim();
        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
    }
}
