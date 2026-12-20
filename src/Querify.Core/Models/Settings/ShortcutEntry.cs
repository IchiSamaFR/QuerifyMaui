using CommunityToolkit.Mvvm.ComponentModel;
using Querify.Core.Enums.Settings;

namespace Querify.Core.Models.Settings;

/// <summary>Ligne de la page Options : une action et son raccourci actuel.</summary>
public sealed partial class ShortcutEntry : ObservableObject
{
    public ShortcutEntry(ShortcutDefinition definition, ShortcutGesture? gesture)
    {
        Definition = definition;
        Gesture = gesture;
    }

    public ShortcutDefinition Definition { get; }

    public string Label => Definition.Label;

    public string ScopeLabel => Definition.Scope == ShortcutScope.Editor ? "Éditeur" : "Partout";

    /// <summary>Raccourci saisi ; null = aucun.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsCustomized))]
    public partial ShortcutGesture? Gesture { get; set; }

    public bool IsCustomized => Gesture != Definition.Default;

    /// <summary>Actions qui utilisent deja ce raccourci (« Aussi utilisé par : … ») ; vide sans conflit.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasWarning))]
    public partial string Warning { get; set; } = string.Empty;

    public bool HasWarning => Warning.Length > 0;
}
