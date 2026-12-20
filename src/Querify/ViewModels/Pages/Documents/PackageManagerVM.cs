using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Querify.Core.Ioc;
using Querify.Core.Models.Packages;
using Querify.Core.Services.Packages;
using Querify.Services.Dialogs;
using Querify.Services.Packages;
using Querify.UI.Extensions;
using Querify.UI.ViewModels;
using Querify.ViewModels.Pages.Shared;
using System.Collections.ObjectModel;

namespace Querify.ViewModels.Pages.Documents;

/// <summary>
/// Onglet « Gestionnaire de packages » : packages NuGet du cache local, ajout depuis une URL nuget.org, une
/// référence collée ou une recherche par nom (installés filtrés + résultats nuget.org), suppression. Singleton : le
/// cache est commun, la vue ne pousse la session que pour rafraîchir.
/// </summary>
[AutoRegister]
public partial class PackageManagerVM : AbstractVM
{
    private const int MinSearchLength = 2;

    // Laisse finir la frappe avant d'interroger nuget.org.
    private static readonly TimeSpan SearchDelay = TimeSpan.FromMilliseconds(350);

    private readonly INuGetPackageService _packages;
    private readonly IDialogService _dialogs;
    private readonly StatusBarVM _status;

    private IReadOnlyList<NuGetCachedPackage> _cached = [];
    private CancellationTokenSource? _searchCancellation;

    public PackageManagerVM(INuGetPackageService packages, IDialogService dialogs, StatusBarVM status)
    {
        _packages = packages;
        _dialogs = dialogs;
        _status = status;
    }

    /// <summary>Session affichée, poussée par la vue ; null quand l'onglet est masqué.</summary>
    [ObservableProperty]
    public partial PackageManagerSession? Session { get; set; }

    /// <summary>Packages du cache correspondant à la saisie (tous si elle est vide).</summary>
    public ObservableCollection<NuGetCachedPackage> Packages { get; } = [];

    /// <summary>Packages de nuget.org pas encore dans le cache, pour la saisie en cours.</summary>
    public ObservableCollection<NuGetSearchResult> SearchResults { get; } = [];

    public string CacheDirectory => _packages.CacheDirectory;

    /// <summary>Nom, URL ou référence du package à rechercher ou ajouter.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(InstallCommand))]
    public partial string Reference { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(InstallCommand))]
    [NotifyCanExecuteChangedFor(nameof(InstallResultCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
    [NotifyCanExecuteChangedFor(nameof(PasteReferenceCommand))]
    public partial bool IsInstalling { get; set; }

    /// <summary>La saisie permet une recherche : la section nuget.org est affichée.</summary>
    [ObservableProperty]
    public partial bool IsSearchActive { get; set; }

    [ObservableProperty]
    public partial bool IsSearching { get; set; }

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

    partial void OnReferenceChanged(string value)
    {
        ApplyFilter();
        ScheduleSearch(value);
    }

    private bool CanInstall() => !IsInstalling && !string.IsNullOrWhiteSpace(Reference);

    private bool CanEdit() => !IsInstalling;

    // Identifiant visé par la saisie (nom, URL, « Id Version »…) ; null si elle est vide ou illisible.
    private static string? GetSearchTerm(string reference)
    {
        if (string.IsNullOrWhiteSpace(reference))
            return null;

        try
        {
            return NuGetReferenceParser.Parse(reference).Id;
        }
        catch (FormatException)
        {
            return null;
        }
    }

    private void ApplyFilter()
    {
        var term = GetSearchTerm(Reference);

        Packages.Clear();
        foreach (var package in _cached.Where(p => term is null || p.Id.Contains(term, StringComparison.OrdinalIgnoreCase)))
            Packages.Add(package);
    }

    private void ScheduleSearch(string reference)
    {
        _searchCancellation?.Cancel();

        var term = GetSearchTerm(reference);
        if (term is null || term.Length < MinSearchLength)
        {
            _searchCancellation = null;
            SearchResults.Clear();
            IsSearchActive = false;
            IsSearching = false;
            return;
        }

        IsSearchActive = true;
        _searchCancellation = new CancellationTokenSource();
        RunSearchAsync(term, _searchCancellation.Token).FireAndForget("Recherche de packages NuGet");
    }

    private async Task RunSearchAsync(string term, CancellationToken token)
    {
        try
        {
            await Task.Delay(SearchDelay, token);
            IsSearching = true;

            var results = await _packages.SearchAsync(term, token);

            // Une version déjà en cache est dans la liste des installés.
            var installed = _cached.Select(p => $"{p.Id}@{p.Version}").ToHashSet(StringComparer.OrdinalIgnoreCase);

            token.ThrowIfCancellationRequested();
            SearchResults.Clear();
            foreach (var result in results.Where(r => !installed.Contains($"{r.Id}@{r.Version}")))
                SearchResults.Add(result);
        }
        catch (OperationCanceledException)
        {
            // Remplacée par une saisie plus récente.
        }
        catch (InvalidOperationException ex)
        {
            WeakReferenceMessenger.Default.LogError(ex, ex.Message);
        }
        finally
        {
            if (!token.IsCancellationRequested)
                IsSearching = false;
        }
    }

    [RelayCommand]
    private Task RefreshAsync() => RunAsBusyAsync(async token =>
    {
        _cached = await Task.Run(_packages.GetCachedPackages, token);
        ApplyFilter();
    }, blocking: false);

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private async Task PasteReferenceAsync()
    {
        var text = await Clipboard.Default.GetTextAsync();
        if (!string.IsNullOrWhiteSpace(text))
            Reference = text.Trim();
    }

    [RelayCommand(CanExecute = nameof(CanInstall))]
    private Task InstallAsync() => InstallReferenceAsync(Reference);

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private Task InstallResultAsync(NuGetSearchResult? result)
        => result is null ? Task.CompletedTask : InstallReferenceAsync($"{result.Id}@{result.Version}");

    private Task InstallReferenceAsync(string reference) => RunAsBusyAsync(async token =>
    {
        IsInstalling = true;
        ErrorMessage = string.Empty;
        try
        {
            var package = await _packages.InstallAsync(reference, new Progress<string>(message => ProgressMessage = message), token);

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
