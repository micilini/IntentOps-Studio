namespace IntentOps.App.ViewModels;

public sealed class IntentOptionViewModel
{
    public IntentOptionViewModel(string id, string name)
    {
        Id = id;
        Name = name;
    }

    public string Id { get; }
    public string Name { get; }
    public string DisplayName => string.IsNullOrWhiteSpace(Id) ? Name : $"{Name} ({Id})";
}
