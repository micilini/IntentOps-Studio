namespace IntentOps.App.ViewModels;

public sealed class ModelTargetOptionViewModel
{
    public ModelTargetOptionViewModel(string id, string displayName, ModelFamilyViewModel? family, bool isNewModel)
    {
        Id = id;
        DisplayName = displayName;
        Family = family;
        IsNewModel = isNewModel;
    }

    public string Id { get; }
    public string DisplayName { get; }
    public ModelFamilyViewModel? Family { get; }
    public bool IsNewModel { get; }
}
