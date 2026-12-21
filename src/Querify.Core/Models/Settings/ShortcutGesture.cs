namespace Querify.Core.Models.Settings;

/// <summary>Raccourci : une combinaison, ou un accord de deux (Ctrl+K, Ctrl+C) pour l'editeur.</summary>
public sealed record ShortcutGesture(ShortcutKeyStroke First, ShortcutKeyStroke? Second = null)
{
    public bool IsChord => Second is not null;

    /// <summary>Texte enregistre : « Ctrl+K, Ctrl+C ».</summary>
    public override string ToString() => Second is null ? First.ToString() : $"{First}, {Second}";

    /// <summary>Texte affiche : « Ctrl+K, Ctrl+C », « Maj+Alt+F ».</summary>
    public string DisplayText => Second is null ? First.DisplayText : $"{First.DisplayText}, {Second.DisplayText}";

    /// <summary>Vrai si les deux raccourcis ne peuvent pas cohabiter : identiques, ou l'un commence l'accord de l'autre.</summary>
    public bool Overlaps(ShortcutGesture other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return First == other.First && (Second is null || other.Second is null || Second == other.Second);
    }

    public static bool TryParse(string? text, out ShortcutGesture? gesture)

    {
        gesture = null;
        if (string.IsNullOrWhiteSpace(text))
            return false;

        var strokes = text.Split(',', StringSplitOptions.TrimEntries);
        if (strokes.Length > 2 || !ShortcutKeyStroke.TryParse(strokes[0], out var first))
            return false;

        ShortcutKeyStroke? second = null;
        if (strokes.Length == 2 && !ShortcutKeyStroke.TryParse(strokes[1], out second))
            return false;

        gesture = new ShortcutGesture(first!, second);
        return true;
    }
}
