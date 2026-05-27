using IntentOps.Contracts.Enums;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Schemas;
using IntentOps.Core.Persistence;

namespace IntentOps.Core.Recommendations;

public sealed class GapDetector
{
    private const int UnknownSampleLimit = 200;

    private readonly SampleRepository sampleRepository;

    public GapDetector(SampleRepository sampleRepository)
    {
        this.sampleRepository = sampleRepository;
    }

    public async Task<GapsReport> DetectAsync(string projectId, BusinessProfile profile, CancellationToken ct)
    {
        IReadOnlyList<SampleRecord> samples = await sampleRepository.ListUnknownAsync(projectId, UnknownSampleLimit, ct);
        return new GapsReport
        {
            Format = SchemaFormats.Gaps,
            Version = SchemaFormats.GapsVersion,
            ProjectId = projectId,
            ProjectName = profile.Business.Name,
            CreatedAt = DateTimeOffset.UtcNow,
            UnknownSamples = samples.Select(sample => new GapEntry
            {
                Text = sample.Text,
                SuggestedIntent = sample.SuggestedIntent,
                Confidence = sample.SuggestedConfidence,
                Reason = sample.ReviewAction == ReviewAction.Unknown
                    ? "Marked as unknown during human review."
                    : "Low confidence suggestion kept for gap analysis."
            }).ToArray()
        };
    }
}
