using Querify.Core.Enums.Settings;

namespace Querify.Core.Models.Settings;

/// <summary>
/// Une combinaison : modificateurs + touche. La touche porte le nom d'une touche virtuelle de l'editeur
/// (A, D0, F5, Space, Plus...), chiffres du pave et +/- du pave deja ramenes a ceux du clavier.
/// </summary>
public sealed record ShortcutKeyStroke(ShortcutModifiers Modifiers, string Key)
{
    private static readonly Dictionary<string, string> KeyLabels = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Space"] = "Espace",
        ["Enter"] = "Entrée",
        ["Escape"] = "Échap",
        ["Backspace"] = "Retour arrière",
        ["Delete"] = "Suppr",
        ["Insert"] = "Inser",
        ["Home"] = "Début",
        ["End"] = "Fin",
        ["PageUp"] = "Page préc.",
        ["PageDown"] = "Page suiv.",
        ["Up"] = "Haut",
        ["Down"] = "Bas",
        ["Left"] = "Gauche",
        ["Right"] = "Droite",
        ["Plus"] = "+",
        ["Minus"] = "-",
        ["Multiply"] = "*",
        ["Divide"] = "/",
        ["Comma"] = ",",
        ["Period"] = ".",
        ["Semicolon"] = ";",
        ["Slash"] = "/",
        ["Backquote"] = "`",
        ["Quote"] = "'",
        ["OpenBracket"] = "[",
        ["CloseBracket"] = "]",
        ["Backslash"] = "\\",
    };

    /// <summary>Touches F1 a F24 : seules touches acceptees sans modificateur.</summary>
    public bool IsFunctionKey => Key.Length >= 2 && Key[0] == 'F' && int.TryParse(Key.AsSpan(1), out var n) && n is >= 1 and <= 24;

    /// <summary>Texte enregistre, en anglais et stable : « Ctrl+Shift+F ».</summary>
    public override string ToString()
    {
        var parts = new List<string>(4);
        if (Modifiers.HasFlag(ShortcutModifiers.Control))
            parts.Add("Ctrl");
        if (Modifiers.HasFlag(ShortcutModifiers.Shift))
            parts.Add("Shift");
        if (Modifiers.HasFlag(ShortcutModifiers.Alt))
            parts.Add("Alt");
        parts.Add(Key);
        return string.Join('+', parts);
    }

    /// <summary>Texte affiche : « Ctrl+Maj+F », « Ctrl+0 » (symboles d'un clavier US : la touche reelle depend de la disposition).</summary>
    public string DisplayText
    {
        get
        {
            var parts = new List<string>(4);
            if (Modifiers.HasFlag(ShortcutModifiers.Control))
                parts.Add("Ctrl");
            if (Modifiers.HasFlag(ShortcutModifiers.Shift))
                parts.Add("Maj");
            if (Modifiers.HasFlag(ShortcutModifiers.Alt))
                parts.Add("Alt");
            parts.Add(KeyLabel(Key));
            return string.Join('+', parts);
        }
    }

    public static bool TryParse(string? text, out ShortcutKeyStroke? stroke)
    {
        stroke = null;
        if (string.IsNullOrWhiteSpace(text))
            return false;

        var modifiers = ShortcutModifiers.None;
        var parts = text.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0)
            return false;

        for (var i = 0; i < parts.Length - 1; i++)
        {
            switch (parts[i].ToUpperInvariant())
            {
                case "CTRL":
                    modifiers |= ShortcutModifiers.Control;
                    break;
                case "SHIFT":
                    modifiers |= ShortcutModifiers.Shift;
                    break;
                case "ALT":
                    modifiers |= ShortcutModifiers.Alt;
                    break;
                default:
                    return false;
            }
        }

        stroke = new ShortcutKeyStroke(modifiers, parts[^1]);
        return true;
    }

    // D0..D9 : chiffres de la rangee du haut.
    private static string KeyLabel(string key)
        => KeyLabels.TryGetValue(key, out var label) ? label
            : key.Length == 2 && key[0] == 'D' && char.IsAsciiDigit(key[1]) ? key[1..]
            : key;
}
