namespace Querify.Core.Enums.Settings;

/// <summary>Ou un raccourci agit.</summary>
public enum ShortcutScope
{
    /// <summary>Raccourci d'un menu : partout dans la fenetre ; un accord (Ctrl+K, Ctrl+D) est traite par <c>MenuShortcut.HandlesChords</c>.</summary>
    Application,

    /// <summary>Raccourci de l'editeur de code, quand il a le focus ; accord possible (Ctrl+K, Ctrl+C).</summary>
    Editor,
}
