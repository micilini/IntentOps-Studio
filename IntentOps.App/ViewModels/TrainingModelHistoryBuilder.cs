using IntentOps.Core.Training;

namespace IntentOps.App.ViewModels;

internal static class TrainingModelHistoryBuilder
{
    public static TrainingModelHistoryContent Build(
        IReadOnlyList<ModelHistoryFamily> history,
        string newModelTargetId)
    {
        List<ModelFamilyViewModel> families = new();
        List<ModelTargetOptionViewModel> targetOptions = new()
        {
            new(newModelTargetId, "Create brand-new model", null, true)
        };

        foreach (ModelHistoryFamily family in history)
        {
            ModelFamilyViewModel vm = new(family);
            families.Add(vm);
            targetOptions.Add(new ModelTargetOptionViewModel(
                family.ModelFamilyId,
                $"Add training run to {family.ModelFamilyName}",
                vm,
                false));
        }

        return new TrainingModelHistoryContent(families, targetOptions);
    }
}

internal sealed record TrainingModelHistoryContent(
    IReadOnlyList<ModelFamilyViewModel> Families,
    IReadOnlyList<ModelTargetOptionViewModel> TargetOptions);
