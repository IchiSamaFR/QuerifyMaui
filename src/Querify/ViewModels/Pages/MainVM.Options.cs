using CommunityToolkit.Mvvm.Input;
using Querify.Core.Models.Settings;

namespace Querify.ViewModels.Pages;

/// <summary>Partie "options" : onglet des options de l'application (raccourcis clavier).</summary>
public partial class MainVM
{
    /// <summary>Un seul onglet : le rouvrir reactive celui deja ouvert.</summary>
    [RelayCommand]
    private void OpenOptions()
    {
        if (Sessions.OfType<OptionsSession>().FirstOrDefault() is { } existing)
        {
            SelectedSession = existing;
            return;
        }

        Add(new OptionsSession());
    }
}
