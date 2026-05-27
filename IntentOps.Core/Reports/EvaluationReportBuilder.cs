using System.Globalization;
using System.Text;
using IntentOps.Core.Reports.Models;

namespace IntentOps.Core.Reports;

public sealed class EvaluationReportBuilder
{
    public string Build(EvaluationReportData data)
    {
        if (data.Metrics is null)
        {
            return "<section class=\"card warn\"><h2>Missing evaluation</h2><p>No model evaluation was found for this project.</p></section>";
        }

        StringBuilder builder = new();
        builder.Append($"""
            <section class="grid">
              <div class="card"><span class="muted">Accuracy</span><div class="metric">{FormatPercent(data.Metrics.Accuracy)}</div></div>
              <div class="card"><span class="muted">Macro F1</span><div class="metric">{FormatPercent(data.Metrics.MacroF1)}</div></div>
              <div class="card"><span class="muted">Micro F1</span><div class="metric">{FormatPercent(data.Metrics.MicroF1)}</div></div>
              <div class="card"><span class="muted">Log Loss</span><div class="metric">{FormatNumber(data.Metrics.LogLoss)}</div></div>
            </section>
            <section class="card">
              <h2>Evaluation metadata</h2>
              <table><tr><th>Field</th><th>Value</th></tr>
              <tr><td>Evaluation id</td><td>{HtmlEscaper.Escape(data.Metrics.EvaluationId ?? "-")}</td></tr>
              <tr><td>Model id</td><td>{HtmlEscaper.Escape(data.Metrics.ModelId ?? "-")}</td></tr>
              <tr><td>Created at</td><td>{HtmlEscaper.Escape(data.Metrics.CreatedAt?.ToString("O") ?? "-")}</td></tr>
              </table>
            </section>
            <section class="card"><h2>Per-intent metrics</h2><table><tr><th>Intent</th><th>Precision</th><th>Recall</th><th>F1</th><th>Support</th><th>Status</th></tr>
            """);
        foreach (var metric in data.Metrics.PerIntentMetrics)
        {
            builder.Append($"<tr><td>{HtmlEscaper.Escape(metric.Intent)}</td><td>{FormatPercent(metric.Precision)}</td><td>{FormatPercent(metric.Recall)}</td><td>{FormatPercent(metric.F1)}</td><td>{metric.Support}</td><td>{HtmlEscaper.Escape(metric.Status ?? "-")}</td></tr>");
        }

        builder.Append("</table></section>");
        AppendConfusionMatrix(builder, data);
        if (data.WeakIntents.Count > 0)
        {
            builder.Append("<section class=\"card warn\"><h2>Weak intents</h2>");
            foreach (string intent in data.WeakIntents)
            {
                builder.Append($"<span class=\"chip\">{HtmlEscaper.Escape(intent)}</span>");
            }

            builder.Append("</section>");
        }

        return builder.ToString();
    }

    private static void AppendConfusionMatrix(StringBuilder builder, EvaluationReportData data)
    {
        string[] intents = data.Metrics!.ConfusionMatrix.Select(cell => cell.ActualIntent).Concat(data.Metrics.ConfusionMatrix.Select(cell => cell.PredictedIntent)).Distinct(StringComparer.Ordinal).OrderBy(intent => intent, StringComparer.Ordinal).ToArray();
        builder.Append("<section class=\"card\"><h2>Confusion matrix</h2><table><tr><th>Actual \\ Predicted</th>");
        foreach (string intent in intents)
        {
            builder.Append($"<th>{HtmlEscaper.Escape(intent)}</th>");
        }

        builder.Append("</tr>");
        foreach (string actual in intents)
        {
            builder.Append($"<tr><th>{HtmlEscaper.Escape(actual)}</th>");
            foreach (string predicted in intents)
            {
                var cell = data.Metrics.ConfusionMatrix.FirstOrDefault(item => item.ActualIntent == actual && item.PredictedIntent == predicted);
                int count = cell?.Count ?? 0;
                string css = actual == predicted ? "ok" : count > 0 ? "warn" : string.Empty;
                builder.Append($"<td class=\"{css}\">{count}</td>");
            }

            builder.Append("</tr>");
        }

        builder.Append("</table></section>");
    }

    private static string FormatPercent(double value)
    {
        return IsInvalid(value) ? "-" : value.ToString("P2", CultureInfo.InvariantCulture);
    }

    private static string FormatNumber(double value)
    {
        return IsInvalid(value) ? "-" : value.ToString("0.0000", CultureInfo.InvariantCulture);
    }

    private static bool IsInvalid(double value)
    {
        return double.IsNaN(value) || double.IsInfinity(value);
    }
}
