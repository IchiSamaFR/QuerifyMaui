using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Core;
using System.Windows.Input;

namespace Querify.UI.Inputs;

[ContentProperty(nameof(ContentView))]
public partial class ButtonView : Border
{
    private bool isPressed;

    [BindableProperty]
    public partial View? ContentView { get; set; }

    [BindableProperty]
    public partial ICommand? Command { get; set; }

    [BindableProperty]
    public partial object? CommandParameter { get; set; }

    [BindableProperty]
    public partial string? Icon { get; set; }

    [BindableProperty]
    public partial string? Text { get; set; }

    [BindableProperty]
    public partial Color TextColor { get; set; } = Colors.Black;

    [BindableProperty]
    public partial Color IconColor { get; set; } = Colors.Black;

    [BindableProperty]
    public partial double IconSize { get; set; } = 16d;

    [BindableProperty]
    public partial LayoutOptions IconVerticalOptions { get; set; } = LayoutOptions.Start;

    [BindableProperty]
    public partial LayoutOptions IconHorizontalOptions { get; set; } = LayoutOptions.Start;

    public event EventHandler? Clicked;

    public ButtonView()
    {
        InitializeComponent();
    }

    // MAUI ne connaît pas l'état Pressed d'un Border : on le pose tant que le doigt ou la souris appuie.
    protected override void ChangeVisualState()
    {
        if (IsEnabled && isPressed)
        {
            VisualStateManager.GoToState(this, "Pressed");
            return;
        }

        base.ChangeVisualState();
    }

    private void TouchBehavior_CurrentTouchStateChanged(object? sender, TouchStateChangedEventArgs e)
    {
        isPressed = e.State == TouchState.Pressed;
        ChangeVisualState();
    }

    private void TouchBehavior_TouchGestureCompleted(object? sender, TouchGestureCompletedEventArgs e)
    {
        if (!IsEnabled)
        {
            return;
        }

        Clicked?.Invoke(this, EventArgs.Empty);

        if (Command?.CanExecute(CommandParameter) == true)
        {
            Command.Execute(CommandParameter);
        }
    }
}
