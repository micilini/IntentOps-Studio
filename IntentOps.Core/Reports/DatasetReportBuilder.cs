using System.Text;
using IntentOps.Core.Reports.Models;

namespace IntentOps.Core.Reports;

public sealed class DatasetReportBuilder
{
    private const int PreviewLimit = 50;

    public string Build(DatasetReportData data)
    {
        if (data.Dataset is null)
        {
            return "<section class=\"card warn\"><h2>Missing dataset</h2><p>No dataset file found for this project.</p></section>";
        }

        StringBuilder builder = new();
        builder.Append($"""
            <section class="grid">
              <div class="card"><span class="muted">Dataset</span><div class="metric">{HtmlEscaper.Escape(data.Dataset.DatasetId)}</div></div>
              <div class="card"><span class="muted">Samples</span><div class="metric">{data.Dataset.Samples.Count}</div></div>
              <div class="card"><span class="muted">Intents</span><div class="metric">{data.SamplesPerIntent.Count}</div></div>
              <div class="card"><span class="muted">Language</span><div class="metric">{HtmlEscaper.Escape(data.Dataset.Language)}</div></div>
            </section>
            <section class="card">
              <h2>Dataset metadata</h2>
              <table><tr><th>Field</th><th>Value</th></tr>
              <tr><td>Business Profile</td><td>{HtmlEscaper.Escape(data.Dataset.BusinessProfileId)}</td></tr>
              <tr><td>Dataset file</td><td>{HtmlEscaper.Escape(data.DatasetFilePath ?? "-")}</td></tr>
              </table>
            </section>
            <section class="card"><h2>Samples per intent</h2><table><tr><th>Intent</th><th>Samples</th></tr>
            """);
        foreach ((string intent, int count) in data.SamplesPerIntent)
        {
            builder.Append($"<tr><td>{HtmlEscaper.Escape(intent)}</td><td>{count}</td></tr>");
        }

        builder.Append("</table></section><section class=\"card\"><h2>Sample preview</h2><table><tr><th>Text</th><th>Intent</th><th>Conversation</th></tr>");
        foreach (var sample in data.Dataset.Samples.Take(PreviewLimit))
        {
            builder.Append($"<tr><td>{HtmlEscaper.Escape(sample.Text)}</td><td>{HtmlEscaper.Escape(sample.Intent)}</td><td>{HtmlEscaper.Escape(sample.SourceConversationId ?? "-")}</td></tr>");
        }

        builder.Append("</table></section>");
        if (data.Warnings.Count > 0)
        {
            builder.Append("<section class=\"card warn\"><h2>Warnings</h2><ul>");
            foreach (string warning in data.Warnings)
            {
                builder.Append($"<li>{HtmlEscaper.Escape(warning)}</li>");
            }

            builder.Append("</ul></section>");
        }

        return builder.ToString();
    }
}
