using CommunityToolkit.Maui;
using Querify.Core.Enums.Settings;
using Querify.Services.Settings;
using System.Windows.Input;

namespace Querify.Views.Controls.Editors.Search;

/// <summary>
/// Barre Rechercher / Remplacer superposee a l'editeur. Elle ne cherche rien elle-meme : saisie, options et
/// commandes sont lues et posees par <see cref="FindReplaceController"/>.
/// </summary>
public partial class FindReplacePopup : ContentView
{
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial string SearchText { get; set; } = string.Empty;

    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial string ReplaceText { get; set; } = string.Empty;

    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial bool IsMatchCase { get; set; }

    /// <summary>Ligne de remplacement affichee (Ctrl+H).</summary>
    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial bool IsReplaceMode { get; set; }

    /// <summary>Compteur (« 2 sur 5 », « Aucun résultat »).</summary>
    [BindableProperty]
    public partial string ResultText { get; set; } = string.Empty;

    [BindableProperty]
    public partial ICommand? FindNextCommand { get; set; }

    [BindableProperty]
    public partial ICommand? FindPreviousCommand { get; set; }

    [BindableProperty]
    public partial ICommand? ReplaceCommand { get; set; }

    [BindableProperty]
    public partial ICommand? ReplaceAllCommand { get; set; }

    [BindableProperty]
    public partial ICommand? CloseCommand { get; set; }

    [BindableProperty(DefaultValueCreatorMethodName = nameof(CreateToggleReplaceCommand))]
    public partial ICommand ToggleReplaceCommand { get; private set; }

    [BindableProperty(DefaultValueCreatorMethodName = nameof(CreateToggleMatchCaseCommand))]
    public partial ICommand ToggleMatchCaseCommand { get; private set; }

    public FindReplacePopup()
    {
        InitializeComponent();

#if WINDOWS
        AttachKeys(SearchInput);
        AttachKeys(ReplaceInput);
#endif
    }

    private static object CreateToggleReplaceCommand(BindableObject bindable)
        => new Command(() => ((FindReplacePopup)bindable).IsReplaceMode = !((FindReplacePopup)bindable).IsReplaceMode);

    private static object CreateToggleMatchCaseCommand(BindableObject bindable)
        => new Command(() => ((FindReplacePopup)bindable).IsMatchCase = !((FindReplacePopup)bindable).IsMatchCase);

    /// <summary>Focus sur la recherche, texte selectionne pour etre remplace d'un coup.</summary>
    public void FocusSearch()
    {
        SearchInput.Focus();
        SearchInput.CursorPosition = 0;
        SearchInput.SelectionLength = SearchInput.Text?.Length ?? 0;
    }

    private static void Execute(ICommand? command)
    {
        if (command?.CanExecute(null) == true)
            command.Execute(null);
    }

#if WINDOWS
    // Entree, Echap et les raccourcis de recherche (F3, Ctrl+F, Ctrl+H par defaut) arrivent au TextBox natif : MAUI n'expose que Completed.
    private void AttachKeys(Entry field)
    {
        field.HandlerChanged += (_, _) =>
        {
            if (field.Handler?.PlatformView is Microsoft.UI.Xaml.UIElement element)
                element.PreviewKeyDown += (_, e) => e.Handled |= HandleKey(field, e.Key);
        };
    }

    private bool HandleKey(Entry field, Windows.System.VirtualKey key)
    {
        var shift = IsDown(Windows.System.VirtualKey.Shift);
        var control = IsDown(Windows.System.VirtualKey.Control);
        var alt = IsDown(Windows.System.VirtualKey.Menu);

        switch (key)
        {
            case Windows.System.VirtualKey.Enter when !control && !alt:
                Execute(shift ? FindPreviousCommand : field == ReplaceInput ? ReplaceCommand : FindNextCommand);
                return true;
            case Windows.System.VirtualKey.Escape:
                Execute(CloseCommand);
                return true;
        }

        if (ShortcutKeys.FromVirtualKey((int)key, control, shift, alt) is not { } stroke)
            return false;

        // Controle cree par le XAML : pas d'injection par constructeur possible.
        var command = Ioc.GetRequiredService<IShortcutService>().Match(ShortcutScope.Editor, stroke, null, out _);
        switch (command)
        {
            case ShortcutCommand.FindNext:
                Execute(FindNextCommand);
                return true;
            case ShortcutCommand.FindPrevious:
                Execute(FindPreviousCommand);
                return true;
            case ShortcutCommand.Find or ShortcutCommand.Replace:
                IsReplaceMode = command == ShortcutCommand.Replace;
                FocusSearch();
                return true;
            default:
                return false;
        }
    }

    private static bool IsDown(Windows.System.VirtualKey key)
        => Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(key).HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down);
#endif
}
