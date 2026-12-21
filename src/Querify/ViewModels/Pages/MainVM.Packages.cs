using CommunityToolkit.Mvvm.Input;
using Querify.Core.Models.Packages;

namespace Querify.ViewModels.Pages;

/// <summary>Partie "packages" : onglet du gestionnaire de packages NuGet.</summary>
public partial class MainVM
{
    /// <summary>Un seul onglet : le rouvrir reactive celui deja ouvert.</summary>
    [RelayCommand]
    private void OpenPackageManager() => OpenTool<PackageManagerSession>();
}
