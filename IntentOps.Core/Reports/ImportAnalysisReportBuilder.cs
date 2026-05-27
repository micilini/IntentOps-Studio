using System.Text;
using IntentOps.Core.Reports.Models;

namespace IntentOps.Core.Reports;

public sealed class ImportAnalysisReportBuilder
{
    public string Build(ImportAnalysisReportData data)
    {
        StringBuilder builder = new();
        builder.Append($"""
            <section class="grid">
              <div class="card"><span class="muted">Imports</span><div class="metric">{data.ImportCount}</div></div>
              <div class="card"><span class="muted">Conversations</span><div class="metric">{data.ConversationCount}</div></div>
              <div class="card"><span class="muted">Messages</span><div class="metric">{data.MessageCount}</div></div>
              <div class="card"><span class="muted">Useful messages</span><div class="metric">{data.UsefulMessageCount}</div></div>
            </section>
            <section class="card">
              <h2>Latest import</h2>
              <table><tr><th>Field</th><th>Value</th></tr>
              <tr><td>Import id</td><td>{HtmlEscaper.Escape(data.LatestImportId ?? "Missing data")}</td></tr>
              <tr><td>Source path</td><td>{HtmlEscaper.Escape(data.LatestSourcePath ?? "-")}</td></tr>
              <tr><td>Source format</td><td>{HtmlEscaper.Escape(data.LatestSourceFormat ?? "-")}</td></tr>
              <tr><td>Imported at</td><td>{HtmlEscaper.Escape(data.LatestImportedAt?.ToString("O") ?? "-")}</td></tr>
              </table>
            </section>
            <section class="card">
              <h2>Message distribution</h2>
              <table><tr><th>Sender</th><th>Count</th></tr>
              <tr><td>Customer</td><td>{data.CustomerMessageCount}</td></tr>
              <tr><td>Bot</td><td>{data.BotMessageCount}</td></tr>
              <tr><td>Agent</td><td>{data.AgentMessageCount}</td></tr>
              <tr><td>Discarded by filter</td><td>{data.DiscardedMessageCount}</td></tr>
              </table>
            </section>
            """);
        AppendTopIntents(builder, data);
        AppendWarnings(builder, data.Warnings);
        return builder.ToString();
    }

    private static void AppendTopIntents(StringBuilder builder, ImportAnalysisReportData data)
    {
        builder.Append("<section class=\"card\"><h2>Top intents</h2><table><tr><th>Intent</th><th>Count</th></tr>");
        foreach ((string intent, int count) in data.TopIntents)
        {
            builder.Append($"<tr><td>{HtmlEscaper.Escape(intent)}</td><td>{count}</td></tr>");
        }

        if (data.TopIntents.Count == 0)
        {
            builder.Append("<tr><td colspan=\"2\">Missing data</td></tr>");
        }

        builder.Append("</table></section>");
    }

    private static void AppendWarnings(StringBuilder builder, IReadOnlyList<string> warnings)
    {
        if (warnings.Count == 0)
        {
            return;
        }

        builder.Append("<section class=\"card warn\"><h2>Warnings</h2><ul>");
        foreach (string warning in warnings)
        {
            builder.Append($"<li>{HtmlEscaper.Escape(warning)}</li>");
        }

        builder.Append("</ul></section>");
    }
}
