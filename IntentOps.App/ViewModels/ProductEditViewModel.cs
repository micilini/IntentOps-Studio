using CommunityToolkit.Mvvm.ComponentModel;
using IntentOps.Contracts.Models;

namespace IntentOps.App.ViewModels;

public partial class ProductEditViewModel : ObservableObject
{
    public ProductEditViewModel()
    {
    }

    public ProductEditViewModel(BusinessProduct product)
    {
        Id = product.Id;
        Name = product.Name;
        Description = product.Description ?? string.Empty;
    }

    [ObservableProperty]
    private string id = string.Empty;

    [ObservableProperty]
    private string name = string.Empty;

    [ObservableProperty]
    private string description = string.Empty;

    public BusinessProduct ToModel()
    {
        return new BusinessProduct
        {
            Id = Id.Trim(),
            Name = Name.Trim(),
            Description = string.IsNullOrWhiteSpace(Description) ? null : Description.Trim()
        };
    }
}
