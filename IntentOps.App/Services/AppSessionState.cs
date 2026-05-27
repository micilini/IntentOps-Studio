using IntentOps.Contracts.Models;

namespace IntentOps.App.Services;

public sealed class AppSessionState
{
    public UserSettings Settings { get; set; } = new();

    public string? CurrentProjectId { get; set; }

    public ProjectMetadata? CurrentProject { get; set; }

    public BusinessProfile? CurrentBusinessProfile { get; set; }

    public void ClearProjectScope()
    {
        CurrentProjectId = null;
        CurrentProject = null;
        CurrentBusinessProfile = null;
    }
}
