using System.Globalization;
using IntentOps.App.Utilities;
using IntentOps.Contracts.Enums;
using IntentOps.Contracts.Models;

namespace IntentOps.App.ViewModels;

public sealed class ReportItemViewModel
{
    public ReportItemViewModel(ReportGenerationResult result)
    {
        Kind = result.Kind;
        TypeText = result.Kind.ToString();
        FileName = result.FileName;
        FilePath = result.FilePath;
        CreatedAtText = result.CreatedAt.ToLocalTime().ToString("g", CultureInfo.CurrentCulture);
        SizeText = $"{Math.Max(1, result.SizeBytes / 1024)} KB";
    }

    public ReportKind Kind { get; }
    public string TypeText { get; }
    public string FileName { get; }
    public string FileNamePreview => TextPreview.Ellipsize(FileName, 48);
    public string FilePath { get; }
    public string CreatedAtText { get; }
    public string SizeText { get; }
}
