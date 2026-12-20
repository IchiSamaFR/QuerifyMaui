using Querify.Core.Enums.Settings;
using Querify.Core.Models.Settings;
using RichEdit.Maui;

namespace Querify.Services.Settings;

/// <summary>
/// Conversions entre les touches recues (editeur, TextBox WinUI : memes codes de touche virtuelle) et les combinaisons
/// des raccourcis, et vers les <see cref="KeyboardAccelerator"/> des menus.
/// </summary>
public static class ShortcutKeys
{
    /// <summary>Touches nommees comprises par les KeyboardAccelerator de MAUI (en plus des lettres, chiffres et F1-F24).</summary>
    private static readonly HashSet<string> AcceleratorNamedKeys = new(StringComparer.Ordinal)
    {
        "Enter", "Escape", "Space", "Tab", "Delete", "Insert", "Home", "End", "PageUp", "PageDown", "Up", "Down", "Left", "Right",
    };

    /// <summary>Combinaison d'une touche de l'editeur ; null pour une touche de modification seule ou inconnue.</summary>
    public static ShortcutKeyStroke? From(EditorKey key, EditorKeyModifiers modifiers)
    {
        if (Normalize(key) is not { } name)
            return null;

        var result = ShortcutModifiers.None;
        if (modifiers.HasFlag(EditorKeyModifiers.Control))
            result |= ShortcutModifiers.Control;
        if (modifiers.HasFlag(EditorKeyModifiers.Shift))
            result |= ShortcutModifiers.Shift;
        if (modifiers.HasFlag(EditorKeyModifiers.Alt))
            result |= ShortcutModifiers.Alt;

        return new ShortcutKeyStroke(result, name);
    }

    /// <summary>Combinaison d'une touche virtuelle Windows (TextBox natif) : EditorKey reprend les memes codes.</summary>
    public static ShortcutKeyStroke? FromVirtualKey(int virtualKey, bool control, bool shift, bool alt)
    {
        var modifiers = EditorKeyModifiers.None;
        if (control)
            modifiers |= EditorKeyModifiers.Control;
        if (shift)
            modifiers |= EditorKeyModifiers.Shift;
        if (alt)
            modifiers |= EditorKeyModifiers.Alt;

        return From((EditorKey)virtualKey, modifiers);
    }

#if WINDOWS
    /// <summary>Combinaison d'une touche WinUI, modificateurs lus sur le clavier au moment de l'evenement.</summary>
    public static ShortcutKeyStroke? FromKeyboard(Windows.System.VirtualKey key)
        => FromVirtualKey((int)key, IsDown(Windows.System.VirtualKey.Control), IsDown(Windows.System.VirtualKey.Shift), IsDown(Windows.System.VirtualKey.Menu));

    private static bool IsDown(Windows.System.VirtualKey key)
        => Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(key).HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down);
#endif

    /// <summary>Touche d'un KeyboardAccelerator de menu ; null si les menus ne savent pas l'exprimer (symboles).</summary>
    public static string? ToAcceleratorKey(string key)
    {
        ArgumentNullException.ThrowIfNull(key);

        if (key.Length == 1 && char.IsAsciiLetterUpper(key[0]))
            return key;
        if (key.Length == 2 && key[0] == 'D' && char.IsAsciiDigit(key[1]))
            return key[1..];
        if (new ShortcutKeyStroke(ShortcutModifiers.None, key).IsFunctionKey || AcceleratorNamedKeys.Contains(key))
            return key;

        return null;
    }

    public static KeyboardAcceleratorModifiers ToAcceleratorModifiers(ShortcutModifiers modifiers)
    {
        var result = KeyboardAcceleratorModifiers.None;
        if (modifiers.HasFlag(ShortcutModifiers.Control))
            result |= KeyboardAcceleratorModifiers.Ctrl;
        if (modifiers.HasFlag(ShortcutModifiers.Shift))
            result |= KeyboardAcceleratorModifiers.Shift;
        if (modifiers.HasFlag(ShortcutModifiers.Alt))
            result |= KeyboardAcceleratorModifiers.Alt;
        return result;
    }

    /// <summary>Chiffres et +/- du pave ramenes a ceux du clavier : un raccourci vaut pour les deux.</summary>
    private static string? Normalize(EditorKey key) => key switch
    {
        EditorKey.None => null,
        >= EditorKey.NumPad0 and <= EditorKey.NumPad9 => $"D{key - EditorKey.NumPad0}",
        EditorKey.Add => nameof(EditorKey.Plus),
        EditorKey.Subtract => nameof(EditorKey.Minus),
        _ => Enum.IsDefined(key) ? key.ToString() : null,
    };
}
