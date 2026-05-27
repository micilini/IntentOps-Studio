namespace IntentOps.Contracts.Options;

public sealed class DetectionOptions
{
    public double LowConfidenceThreshold { get; init; } = DefaultValues.LowConfidenceThreshold;
    public double MediumConfidenceThreshold { get; init; } = DefaultValues.MediumConfidenceThreshold;
    public double HighConfidenceThreshold { get; init; } = DefaultValues.HighConfidenceThreshold;
    public bool UseRuleDetection { get; init; } = true;
    public bool UseSimilarityDetection { get; init; } = true;
    public bool UseModelDetection { get; init; } = false;
    public int MinimumUsefulMessageLength { get; init; } = 3;
    public int MaximumUsefulMessageLength { get; init; } = 600;
    public bool AllowLongUsefulMessages { get; init; }
    public bool IgnoreNonCustomerMessages { get; init; } = true;
    public bool IgnoreStopMessages { get; init; } = true;
    public bool IgnorePunctuationOnlyMessages { get; init; } = true;
}
