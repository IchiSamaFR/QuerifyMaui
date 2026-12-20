using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Querify.Core.Ioc;
using Querify.Core.Models.Packages;
using Querify.Core.Services.Packages;
using Querify.Services.Dialogs;
using Querify.UI.Extensions;
using Querify.UI.ViewModels;
using Querify.ViewModels.Pages.Shared;
using System.Collections.ObjectModel;

namespace Querify.ViewModels.Pages.Documents;

/// <summary>
/// Onglet « Gestionnaire de packages » : packages NuGet du cache local, ajout depuis une URL nuget.org ou une
/// référence collée, suppression. Singleton : le cache est commun, la vue ne pousse la session que pour rafraîchir.
/// </summary>
[AutoRegister]
public partial class PackageManagerVM : AbstractVM
{
    private readonly INuGetPackageService _packages;
    private readonly IDialogService _dialogs;
    private readonly StatusBarVM _status;

    public PackageManagerVM(INuGetPackageService packages, IDialogService dialogs, StatusBarVM status)
    {
        _packages = packages;
        _dialogs = dialogs;
        _status = status;
    }

    /// <summary>Session affichée, poussée par la vue ; null quand l'onglet est masqué.</summary>
    [ObservableProperty]
    public partial PackageManagerSession? Session { get; set; }

    public ObservableCollection<NuGetCachedPackage> Packages { get; } = [];

    public string CacheDirectory => _packages.CacheDirectory;

    /// <summary>URL ou référence du package à ajouter.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(InstallCommand))]
    public partial string Reference { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(InstallCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
    [NotifyCanExecuteChangedFor(nameof(PasteReferenceCommand))]
    public partial bool IsInstalling { get; set; }

    /// <summary>Étape en cours de l'ajout (recherche de version, téléchargement…).</summary>
    [ObservableProperty]
    public partial string ProgressMessage { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    public partial string ErrorMessage { get; set; } = string.Empty;

    public bool HasError => ErrorMessage.Length > 0;

    // L'onglet redevient visible : le cache a pu changer (autre onglet, explorateur).
    partial void OnSessionChanged(PackageManagerSession? value)
    {
        if (value is not null)
            RefreshCommand.Execute(null);
    }

    private bool CanInstall() => !IsInstalling && !string.IsNullOrWhiteSpace(Reference);

    private bool CanEdit() => !IsInstalling;

    [RelayCommand]
    private Task RefreshAsync() => RunAsBusyAsync(async token =>
    {
        var packages = await Task.Run(_packages.GetCachedPackages, token);

        Packages.Clear();
        foreach (var package in packages)
            Packages.Add(package);
    }, blocking: false);

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private async Task PasteReferenceAsync()
    {
        var text = await Clipboard.Default.GetTextAsync();
        if (!string.IsNullOrWhiteSpace(text))
            Reference = text.Trim();
    }

    [RelayCommand(CanExecute = nameof(CanInstall))]
    private Task InstallAsync() => RunAsBusyAsync(async token =>
    {
        IsInstalling = true;
        ErrorMessage = string.Empty;
        try
        {
            var package = await _packages.InstallAsync(Reference, new Progress<string>(message => ProgressMessage = message), token);

            Reference = string.Empty;
            _status.Set($"Package {package.Id} {package.Version} ajouté au cache.");
            await RefreshAsync();
        }
        catch (Exception ex) when (ex is FormatException or InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            // Affichée sous la saisie, la barre d'état et le journal la reçoivent aussi.
            ErrorMessage = ex.Message;
            WeakReferenceMessenger.Default.LogError(ex, ex.Message);
        }
        finally
        {
            IsInstalling = false;
            ProgressMessage = string.Empty;
        }
    }, blocking: false);

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private async Task DeleteAsync(NuGetCachedPackage? package)
    {
        if (package is null)
            return;

        var confirmed = await _dialogs.ConfirmAsync(
            "Supprimer le package",
            $"Supprimer {package.Id} {package.Version} du cache local ?",
            "Supprimer");

        if (!confirmed)
            return;

        await RunAsBusyAsync(async token =>
        {
            await Task.Run(() => _packages.DeleteCachedPackage(package), token);
            _status.Set($"Package {package.Id} {package.Version} supprimé du cache.");
            await RefreshAsync();
        }, blocking: false);
    }
}
