namespace IntentOps.Core.Training;

internal sealed class PredictionDataRow
{
    public string PredictedLabel { get; set; } = string.Empty;
    public float[] Score { get; set; } = Array.Empty<float>();
}
