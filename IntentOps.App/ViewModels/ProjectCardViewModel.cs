using System.Globalization;
using IntentOps.Contracts.Models;

namespace IntentOps.App.ViewModels;

public sealed class ProjectCardViewModel
{
    public ProjectCardViewModel(RecentProject project)
    {
        ProjectId = project.ProjectId;
        Name = project.Name;
        Path = project.Path;
        Language = project.Language;
        Industry = project.Industry;
        LastOpenedAt = project.LastOpenedAt;
    }

    public string ProjectId { get; }
    public string Name { get; }
    public string Path { get; }
    public string? Language { get; }
    public string? Industry { get; }
    public string LastOpenedAt { get; }

    public string Subtitle
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(Industry) && !string.IsNullOrWhiteSpace(Language))
            {
                return $"{Industry} - {Language}";
            }

            if (!string.IsNullOrWhiteSpace(Language))
            {
                return Language;
            }

            if (!string.IsNullOrWhiteSpace(Industry))
            {
                return Industry;
            }

            return "Offline workspace";
        }
    }

    public string LastOpenedDisplay
    {
        get
        {
            return DateTimeOffset.TryParse(LastOpenedAt, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTimeOffset parsed)
                ? $"Last opened {parsed.ToLocalTime():g}"
                : "Last opened recently";
        }
    }
}
