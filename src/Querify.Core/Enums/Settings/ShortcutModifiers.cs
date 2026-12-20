namespace Querify.Core.Enums.Settings;

/// <summary>Touches de modification d'un raccourci.</summary>
[Flags]
public enum ShortcutModifiers
{
    None = 0,
    Control = 1,
    Shift = 2,
    Alt = 4,
}
