using CommunityToolkit.Maui;
using Querify.Core.Enums.Settings;
using Querify.Core.Models.Settings;
using Querify.Services.Settings;

namespace Querify.Views.Controls.Settings;

/// <summary>
/// Champ de saisie d'un raccourci : cliqué, il affiche les touches au fur et à mesure et enregistre le raccourci quand
/// toutes les touches sont relâchées, puis rend le focus. Deux combinaisons enchaînées sans relâcher (Ctrl maintenu :
/// K puis D) forment un accord (Ctrl+K, Ctrl+D).
/// </summary>
public partial class ShortcutCaptureField : ContentView
{
    private const string Prompt = "Appuyez sur une combinaison…";

    /// <summary>Raccourci saisi ; null = aucun.</summary>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial ShortcutGesture? Gesture { get; set; }

    /// <summary>En attente d'une combinaison (champ sélectionné).</summary>
    [BindableProperty]
    public partial bool IsCapturing { get; private set; }

    /// <summary>Saisie en cours, affichée à la place du raccourci.</summary>
    [BindableProperty]
    public partial string PreviewText { get; private set; } = Prompt;

    /// <summary>Un champ attend une combinaison : les raccourcis de la fenetre ne doivent pas s'executer.</summary>
    public static bool IsAnyCapturing { get; private set; }

    /// <summary>Combinaisons pressées depuis la sélection du champ (deux au plus : accord).</summary>
    private readonly List<ShortcutKeyStroke> _strokes = [];

    public ShortcutCaptureField()
    {
        InitializeComponent();

        Input.Focused += (_, _) =>
        {
            _strokes.Clear();
            PreviewText = Prompt;
            IsCapturing = IsAnyCapturing = true;
        };
        Input.Unfocused += (_, _) =>
        {
            _strokes.Clear();
            IsCapturing = IsAnyCapturing = false;
        };

#if WINDOWS
        Input.HandlerChanged += (_, _) =>
        {
            if (Input.Handler?.PlatformView is not Microsoft.UI.Xaml.UIElement element)
                return;

            element.PreviewKeyDown += (_, e) => e.Handled = HandleKeyDown(e.Key, e.KeyStatus.WasKeyDown);
            element.PreviewKeyUp += (_, e) => e.Handled = HandleKeyUp();
        };
#endif
    }

    /// <summary>Ajoute une combinaison : la deuxième fait un accord, une suivante remplace la deuxième.</summary>
    private void AddStroke(ShortcutKeyStroke stroke)
    {
        if (_strokes.Count == 2)
            _strokes[1] = stroke;
        else
            _strokes.Add(stroke);
    }

    /// <summary>Toutes les touches relâchées : enregistre ce qui a été pressé et rend le focus.</summary>
    private void Commit()
    {
        if (_strokes.Count > 0)
            Gesture = new ShortcutGesture(_strokes[0], _strokes.Count > 1 ? _strokes[1] : null);

        Input.Unfocus();
    }

    private void UpdatePreview(ShortcutModifiers held)
        => PreviewText = _strokes.Count > 0
            ? string.Join(", ", _strokes.Select(s => s.DisplayText))
            : held != ShortcutModifiers.None
                ? new ShortcutKeyStroke(held, "…").DisplayText
                : Prompt;

#if WINDOWS
    // Toutes les touches sont gardees (menus compris : Ctrl+S ne doit pas enregistrer pendant la saisie), sauf Tab seul.
    private bool HandleKeyDown(Windows.System.VirtualKey key, bool isRepeat)
    {
        var held = HeldModifiers();

        if (key == Windows.System.VirtualKey.Tab && held == ShortcutModifiers.None && _strokes.Count == 0)
            return false;

        if (key == Windows.System.VirtualKey.Escape && held == ShortcutModifiers.None)
        {
            // Annulation : rien n'est enregistre.
            _strokes.Clear();
            Input.Unfocus();
            return true;
        }

        // Touche maintenue (repetition) : deja comptee.
        if (!isRepeat && ShortcutKeys.FromKeyboard(key) is { } stroke)
            AddStroke(stroke);

        UpdatePreview(held);
        return true;
    }

    private bool HandleKeyUp()
    {
        if (!IsCapturing)
            return false;

        // Lu apres le relachement : la touche relachee n'est plus comptee.
        var held = HeldModifiers();
        if (held != ShortcutModifiers.None || _strokes.Count == 0)
        {
            UpdatePreview(held);
            return true;
        }

        Commit();
        return true;
    }

    private static ShortcutModifiers HeldModifiers()
    {
        var held = ShortcutModifiers.None;
        if (IsDown(Windows.System.VirtualKey.Control))
            held |= ShortcutModifiers.Control;
        if (IsDown(Windows.System.VirtualKey.Shift))
            held |= ShortcutModifiers.Shift;
        if (IsDown(Windows.System.VirtualKey.Menu))
            held |= ShortcutModifiers.Alt;
        return held;
    }

    private static bool IsDown(Windows.System.VirtualKey key)
        => Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(key).HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down);
#endif
}
