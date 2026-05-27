using System.Text;
using IntentOps.Contracts.Enums;
using IntentOps.Core.Reports.Models;

namespace IntentOps.Core.Reports;

public sealed class RecommendationsReportBuilder
{
    public string Build(RecommendationsReportData data)
    {
        StringBuilder builder = new();
        int recommendations = data.Recommendations?.Recommendations.Count ?? 0;
        int gaps = data.Gaps?.UnknownSamples.Count ?? 0;
        int critical = data.Recommendations?.Recommendations.Count(item => item.Severity == RecommendationSeverity.Critical) ?? 0;
        int handoff = data.Recommendations?.Recommendations.Count(item => item.Type == RecommendationType.HandoffRule) ?? 0;
        builder.Append($"""
            <section class="grid">
              <div class="card"><span class="muted">Recommendations</span><div class="metric">{recommendations}</div></div>
              <div class="card"><span class="muted">Critical</span><div class="metric">{critical}</div></div>
              <div class="card"><span class="muted">Handoff candidates</span><div class="metric">{handoff}</div></div>
              <div class="card"><span class="muted">Unknown gaps</span><div class="metric">{gaps}</div></div>
            </section>
            <section class="card"><h2>Recommendations</h2><table><tr><th>Type</th><th>Severity</th><th>Title</th><th>Evidence</th><th>Action</th></tr>
            """);
        foreach (var recommendation in data.Recommendations?.Recommendations ?? [])
        {
            builder.Append($"<tr><td>{HtmlEscaper.Escape(recommendation.Type.ToString())}</td><td>{HtmlEscaper.Escape(recommendation.Severity.ToString())}</td><td>{HtmlEscaper.Escape(recommendation.Title)}</td><td>{recommendation.EvidenceCount}</td><td>{HtmlEscaper.Escape(recommendation.SuggestedAction)}</td></tr>");
        }

        builder.Append("</table></section><section class=\"card\"><h2>Evidence</h2>");
        foreach (var recommendation in data.Recommendations?.Recommendations ?? [])
        {
            builder.Append($"<h3>{HtmlEscaper.Escape(recommendation.Title)}</h3><p>{HtmlEscaper.Escape(recommendation.Reason)}</p><ul>");
            foreach (string sample in recommendation.SampleTexts)
            {
                builder.Append($"<li>{HtmlEscaper.Escape(sample)}</li>");
            }

            builder.Append("</ul>");
        }

        builder.Append("</section><section class=\"card\"><h2>Gaps</h2><table><tr><th>Sample</th><th>Suggested intent</th><th>Confidence</th><th>Reason</th></tr>");
        foreach (var gap in data.Gaps?.UnknownSamples ?? [])
        {
            builder.Append($"<tr><td>{HtmlEscaper.Escape(gap.Text)}</td><td>{HtmlEscaper.Escape(gap.SuggestedIntent ?? "-")}</td><td>{(gap.Confidence.HasValue ? gap.Confidence.Value.ToString("P1") : "-")}</td><td>{HtmlEscaper.Escape(gap.Reason ?? "-")}</td></tr>");
        }

        builder.Append("</table></section>");
        return builder.ToString();
    }
}
