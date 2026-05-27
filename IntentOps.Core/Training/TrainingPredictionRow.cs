namespace IntentOps.Core.Training;

internal sealed class TrainingPredictionRow
{
    public string Intent { get; set; } = string.Empty;
    public string PredictedLabel { get; set; } = string.Empty;
}
