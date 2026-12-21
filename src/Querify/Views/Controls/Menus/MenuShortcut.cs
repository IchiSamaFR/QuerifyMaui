using Querify.Core.Enums.Settings;
using Querify.Core.Models.Settings;
using Querify.Services.Settings;
using Querify.Views.Controls.Settings;

namespace Querify.Views.Controls.Menus;

/// <summary>
/// Raccourci d'un element de menu tire de <see cref="IShortcutService"/> (<c>c:MenuShortcut.Command="Save"</c>) au lieu d'un
/// KeyboardAccelerator ecrit en dur : il suit les modifications de la page Options. Un accord (Ctrl+K, Ctrl+D) ne s'exprime
/// pas en KeyboardAccelerator : <c>c:MenuShortcut.HandlesChords="True"</c> sur la racine de la page l'execute a sa place.
/// </summary>
public static class MenuShortcut
{
    public static readonly BindableProperty CommandProperty =
        BindableProperty.CreateAttached("Command", typeof(ShortcutCommand), typeof(MenuShortcut), ShortcutCommand.None, propertyChanged: OnCommandChanged);

    public static readonly BindableProperty HandlesChordsProperty =
        BindableProperty.CreateAttached("HandlesChords", typeof(bool), typeof(MenuShortcut), false, propertyChanged: OnHandlesChordsChanged);

    /// <summary>Elements a mettre a jour quand un raccourci change ; references faibles : un menu recree libere les anciens.</summary>
    private static readonly List<WeakReference<MenuFlyoutItem>> Items = [];

    private static IShortcutService? _shortcuts;

    /// <summary>Premiere combinaison d'un accord de menu, en attente de la seconde.</summary>
    private static ShortcutKeyStroke? _pendingChord;

    // Propriete attachee posee par le XAML : pas d'injection par constructeur possible.
    private static IShortcutService Shortcuts
    {
        get
        {
            if (_shortcuts is null)
            {
                _shortcuts = Ioc.GetRequiredService<IShortcutService>();
                _shortcuts.Changed += (_, _) => ApplyAll();
            }

            return _shortcuts;
        }
    }

    public static bool GetHandlesChords(BindableObject bindable) => (bool)bindable.GetValue(HandlesChordsProperty);

    public static void SetHandlesChords(BindableObject bindable, bool value) => bindable.SetValue(HandlesChordsProperty, value);

    public static ShortcutCommand GetCommand(BindableObject bindable) => (ShortcutCommand)bindable.GetValue(CommandProperty);

    public static void SetCommand(BindableObject bindable, ShortcutCommand value) => bindable.SetValue(CommandProperty, value);

    private static void OnCommandChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is not MenuFlyoutItem item)
            return;

        Items.RemoveAll(r => !r.TryGetTarget(out var target) || target == item);
        Items.Add(new WeakReference<MenuFlyoutItem>(item));

        // Le natif (texte du raccourci) n'existe qu'une fois le handler cree.
        item.HandlerChanged -= OnItemHandlerChanged;
        item.HandlerChanged += OnItemHandlerChanged;
        Apply(item, Shortcuts);
    }

    private static void OnItemHandlerChanged(object? sender, EventArgs e)
    {
        if (sender is MenuFlyoutItem item)
            Apply(item, Shortcuts);
    }

    private static void ApplyAll()
    {
        Items.RemoveAll(r => !r.TryGetTarget(out _));
        foreach (var reference in Items)
        {
            if (reference.TryGetTarget(out var item))
                Apply(item, _shortcuts!);
        }
    }

    /// <summary>Execute la commande de l'element de menu associe ; faux si aucun ou s'il est desactive.</summary>
    private static bool Invoke(ShortcutCommand command)
    {
        foreach (var reference in Items)
        {
            if (!reference.TryGetTarget(out var item) || GetCommand(item) != command)
                continue;

            if (item.Command?.CanExecute(item.CommandParameter) != true)
                return false;

            item.Command.Execute(item.CommandParameter);
            return true;
        }

        return false;
    }

    private static void OnHandlesChordsChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is not VisualElement root)
            return;

        // L'element natif n'existe qu'une fois le handler cree.
        root.HandlerChanged -= OnRootHandlerChanged;
        if ((bool)newValue)
        {
            root.HandlerChanged += OnRootHandlerChanged;
            AttachRoot(root);
        }
    }

    private static void OnRootHandlerChanged(object? sender, EventArgs e)
    {
        if (sender is VisualElement root)
            AttachRoot(root);
    }

    private static void AttachRoot(VisualElement root)
    {
#if WINDOWS
        // PreviewKeyDown descend de la racine : vu avant l'editeur, qui retient ses propres accords.
        if (root.Handler?.PlatformView is Microsoft.UI.Xaml.UIElement element)
        {
            element.PreviewKeyDown -= OnRootPreviewKeyDown;
            element.PreviewKeyDown += OnRootPreviewKeyDown;
        }
#endif
    }

#if WINDOWS
    private static void OnRootPreviewKeyDown(object sender, Microsoft.UI.Xaml.Input.KeyRoutedEventArgs e)
    {
        // Saisie d'un raccourci dans la page Options : la combinaison est enregistree, pas executee.
        if (ShortcutCaptureField.IsAnyCapturing)
        {
            _pendingChord = null;
            return;
        }

        // Une touche de modification seule ne rompt pas l'accord.
        if (ShortcutKeys.FromKeyboard(e.Key) is not { } stroke)
            return;

        var shortcuts = Shortcuts;
        var pending = _pendingChord;
        _pendingChord = null;

        if (pending is not null
            && shortcuts.Match(ShortcutScope.Application, stroke, pending, out _) is var command and not ShortcutCommand.None
            && Invoke(command))
        {
            e.Handled = true;
            shortcuts.ResetPendingChords();
            return;
        }

        // Debut d'accord : la touche continue son chemin (l'editeur peut commencer le sien, ex. Ctrl+K, Ctrl+C).
        shortcuts.Match(ShortcutScope.Application, stroke, null, out var isChordStart);
        if (isChordStart)
            _pendingChord = stroke;
    }
#endif

    private static void Apply(MenuFlyoutItem item, IShortcutService shortcuts)
    {
        item.KeyboardAccelerators.Clear();

        var current = shortcuts.Get(GetCommand(item));

#if WINDOWS
        // WinUI garde le texte du raccourci calcule a l'ouverture : on le fixe, il suit aussi les accords (Ctrl+K, Ctrl+D).
        // Une espace masque le texte quand il n'y a aucun raccourci.
        if (item.Handler?.PlatformView is Microsoft.UI.Xaml.Controls.MenuFlyoutItem native)
            native.KeyboardAcceleratorTextOverride = current?.DisplayText ?? " ";
#endif

        // Un accord ou un symbole ne s'exprime pas en KeyboardAccelerator : la page Options les refuse pour les menus.
        if (current is { IsChord: false } gesture && ShortcutKeys.ToAcceleratorKey(gesture.First.Key) is { } key)
        {
            item.KeyboardAccelerators.Add(new KeyboardAccelerator
            {
                Modifiers = ShortcutKeys.ToAcceleratorModifiers(gesture.First.Modifiers),
                Key = key,
            });
        }

        // La barre de menus native ne relit pas la collection d'elle-meme.
        item.Handler?.UpdateValue(nameof(IMenuFlyoutItem.KeyboardAccelerators));
    }
}
