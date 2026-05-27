using CommunityToolkit.Mvvm.ComponentModel;
using IntentOps.Contracts.Models;

namespace IntentOps.App.ViewModels;

public partial class GlossaryTermEditViewModel : ObservableObject
{
    public GlossaryTermEditViewModel()
    {
    }

    public GlossaryTermEditViewModel(GlossaryTerm term)
    {
        Term = term.Term;
        Meaning = term.Meaning;
    }

    [ObservableProperty]
    private string term = string.Empty;

    [ObservableProperty]
    private string meaning = string.Empty;

    public GlossaryTerm ToModel()
    {
        return new GlossaryTerm
        {
            Term = Term.Trim(),
            Meaning = Meaning.Trim()
        };
    }
}
