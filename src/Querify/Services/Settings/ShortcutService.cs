using System.ComponentModel;
using Querify.Core.Enums.Settings;
using Querify.Core.Ioc;
using Querify.Core.Models.Settings;

namespace Querify.Services.Settings;

/// <inheritdoc cref="IShortcutService"/>
[AutoRegister(As = typeof(IShortcutService))]
public sealed class ShortcutService : IShortcutService
{
    private readonly UserPreferences _preferences;

    /// <summary>Raccourcis en vigueur, recalcules a chaque changement des preferences.</summary>
    private Dictionary<ShortcutCommand, ShortcutGesture?> _gestures = [];

    public ShortcutService(IUserPreferencesStore preferences)
    {
        _preferences = preferences.Preferences;
        _preferences.PropertyChanged += OnPreferencesPropertyChanged;
        Rebuild();
    }

    public event EventHandler? Changed;

    public event EventHandler? PendingChordsReset;

    public void ResetPendingChords() => PendingChordsReset?.Invoke(this, EventArgs.Empty);

    public ShortcutGesture? Get(ShortcutCommand command) => _gestures.GetValueOrDefault(command);

    public void Set(ShortcutCommand command, ShortcutGesture? gesture)
    {
        // Le raccourci d'origine n'est pas enregistre : un changement des valeurs d'origine s'appliquera.
        var overrides = new Dictionary<string, string>(_preferences.Shortcuts);
        if (gesture == ShortcutCatalog.Get(command).Default)
            overrides.Remove(command.ToString());
        else
            overrides[command.ToString()] = gesture?.ToString() ?? string.Empty;

        _preferences.Shortcuts = overrides;
    }

    public void Reset(ShortcutCommand command) => Set(command, ShortcutCatalog.Get(command).Default);

    public void ResetAll() => _preferences.Shortcuts = [];

    public string? Validate(ShortcutCommand command, ShortcutGesture gesture)
    {
        ArgumentNullException.ThrowIfNull(gesture);
        var definition = ShortcutCatalog.Get(command);

        // Sans modificateur, la touche ne pourrait plus etre tapee dans l'editeur.
        foreach (var stroke in new[] { gesture.First, gesture.Second })
        {
            if (stroke is not null && stroke.Modifiers == ShortcutModifiers.None && !stroke.IsFunctionKey)
                return "Ajoutez Ctrl, Alt ou Maj (seules les touches F1 à F24 peuvent s'en passer).";
        }

        // Un accord de menu est traite par la fenetre, pas par un KeyboardAccelerator : toute touche convient.
        if (definition.Scope == ShortcutScope.Application && !gesture.IsChord && ShortcutKeys.ToAcceleratorKey(gesture.First.Key) is null)
            return "Cette touche n'est pas prise en charge par les menus : choisissez une lettre, un chiffre, une touche F ou une touche nommée.";

        return null;
    }

    public IReadOnlyList<ShortcutDefinition> FindConflicts(ShortcutCommand command, ShortcutGesture gesture)
    {
        ArgumentNullException.ThrowIfNull(gesture);
        return [.. ShortcutCatalog.All.Where(d => d.Command != command && Get(d.Command) is { } other && other.Overlaps(gesture))];
    }

    public ShortcutCommand Match(ShortcutScope scope, ShortcutKeyStroke stroke, ShortcutKeyStroke? pending, out bool isChordStart)
    {
        ArgumentNullException.ThrowIfNull(stroke);
        isChordStart = false;

        foreach (var definition in ShortcutCatalog.All)
        {
            if (definition.Scope != scope || Get(definition.Command) is not { } gesture)
                continue;

            if (pending is not null)
            {
                if (gesture.First == pending && gesture.Second == stroke)
                    return definition.Command;
            }
            else if (gesture.First == stroke)
            {
                if (gesture.Second is null)
                    return definition.Command;
                isChordStart = true;
            }
        }

        return ShortcutCommand.None;
    }

    private void OnPreferencesPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(UserPreferences.Shortcuts))
            return;

        Rebuild();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Valeur d'origine, sauf si les preferences en donnent une lisible (vide = aucun raccourci).</summary>
    private void Rebuild()
    {
        var overrides = _preferences.Shortcuts;
        _gestures = ShortcutCatalog.All.ToDictionary(d => d.Command, d =>
        {
            if (!overrides.TryGetValue(d.Command.ToString(), out var text))
                return d.Default;
            if (text.Length == 0)
                return null;
            return ShortcutGesture.TryParse(text, out var gesture) ? gesture : d.Default;
        });
    }
}
