using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Querify.Core.Ioc;
using Querify.Core.Models.Settings;
using Querify.Services.Dialogs;
using Querify.Services.Settings;
using Querify.UI.ViewModels;
using Querify.ViewModels.Pages.Shared;

namespace Querify.ViewModels.Pages.Documents;

/// <summary>
/// Onglet « Options » : raccourcis clavier des menus et de l'éditeur. Chaque saisie est validée puis enregistrée
/// aussitôt ; les conflits sont signalés sur les lignes concernées. Singleton, comme les autres VM d'onglet.
/// </summary>
[AutoRegister]
public partial class OptionsVM : AbstractVM
{
    private readonly IShortcutService _shortcuts;
    private readonly IDialogService _dialogs;
    private readonly StatusBarVM _status;
    private readonly List<ShortcutEntry> _entries;

    /// <summary>Vrai pendant la recopie depuis le service : ces changements ne sont pas des saisies.</summary>
    private bool _isRefreshing;

    public OptionsVM(IShortcutService shortcuts, IDialogService dialogs, StatusBarVM status)
    {
        _shortcuts = shortcuts;
        _dialogs = dialogs;
        _status = status;

        _entries = [.. ShortcutCatalog.All.Select(d => new ShortcutEntry(d, shortcuts.Get(d.Command)))];
        foreach (var entry in _entries)
            entry.PropertyChanged += OnEntryPropertyChanged;

        _shortcuts.Changed += (_, _) => Refresh();
        Refresh();
        Rebuild();
    }

    /// <summary>Session affichée, poussée par la vue ; null quand l'onglet est masqué.</summary>
    [ObservableProperty]
    public partial OptionsSession? Session { get; set; }

    /// <summary>Actions groupées par catégorie, filtrées par <see cref="Filter"/>.</summary>
    public ObservableCollection<ShortcutGroup> Groups { get; } = [];

    /// <summary>Recherche sur le libellé de l'action ou sur son raccourci (« Ctrl+K »).</summary>
    [ObservableProperty]
    public partial string Filter { get; set; } = string.Empty;

    partial void OnFilterChanged(string value) => Rebuild();

    [RelayCommand]
    private void Reset(ShortcutEntry entry) => _shortcuts.Reset(entry.Definition.Command);

    [RelayCommand]
    private void Clear(ShortcutEntry entry) => _shortcuts.Set(entry.Definition.Command, null);

    [RelayCommand]
    private async Task ResetAllAsync()
    {
        if (!await _dialogs.ConfirmAsync("Rétablir les raccourcis", "Tous les raccourcis reviennent à ceux d'origine.", "Rétablir"))
            return;

        _shortcuts.ResetAll();
        _status.Set("Raccourcis d'origine rétablis.");
    }

    private void OnEntryPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_isRefreshing || e.PropertyName != nameof(ShortcutEntry.Gesture) || sender is not ShortcutEntry entry)
            return;

        var command = entry.Definition.Command;
        if (entry.Gesture is { } gesture && _shortcuts.Validate(command, gesture) is { } error)
        {
            _status.Set(error, isError: true);
            Refresh();
            return;
        }

        _shortcuts.Set(command, entry.Gesture);
        if (entry.Gesture is { } assigned && _shortcuts.FindConflicts(command, assigned) is { Count: > 0 } conflicts)
            _status.Set($"{assigned.DisplayText} est aussi utilisé par : {string.Join(", ", conflicts.Select(c => c.Label))}.", isError: true);
        else
            _status.Set($"Raccourci de « {entry.Label} » : {entry.Gesture?.DisplayText ?? "aucun"}.");
    }

    /// <summary>Raccourcis et conflits relus depuis le service (saisie refusée, rétablissement, chargement).</summary>
    private void Refresh()
    {
        _isRefreshing = true;
        try
        {
            foreach (var entry in _entries)
            {
                var command = entry.Definition.Command;
                entry.Gesture = _shortcuts.Get(command);
                entry.Warning = entry.Gesture is { } gesture && _shortcuts.FindConflicts(command, gesture) is { Count: > 0 } conflicts
                    ? $"Aussi utilisé par : {string.Join(", ", conflicts.Select(c => c.Label))}"
                    : string.Empty;
            }
        }
        finally
        {
            _isRefreshing = false;
        }
    }

    private void Rebuild()
    {
        var filter = Filter.Trim();
        var visible = _entries.Where(e => filter.Length == 0
            || e.Label.Contains(filter, StringComparison.CurrentCultureIgnoreCase)
            || (e.Gesture?.DisplayText.Contains(filter, StringComparison.CurrentCultureIgnoreCase) ?? false));

        Groups.Clear();
        foreach (var group in visible.GroupBy(e => e.Definition.Category))
            Groups.Add(new ShortcutGroup(group.Key, group));
    }
}
