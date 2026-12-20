using System.Collections.ObjectModel;

namespace Querify.Core.Models.Settings;

/// <summary>Groupe de la page Options (Fichier, Éditeur de code…).</summary>
public sealed class ShortcutGroup(string name, IEnumerable<ShortcutEntry> entries) : ObservableCollection<ShortcutEntry>(entries)
{
    public string Name { get; } = name;
}
