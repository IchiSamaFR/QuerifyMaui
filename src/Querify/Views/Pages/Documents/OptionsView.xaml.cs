using CommunityToolkit.Maui;
using Querify.Core.Models.Settings;
using Querify.ViewModels.Pages.Documents;

namespace Querify.Views.Pages.Documents;

/// <summary>Onglet des options ; <see cref="Session"/> est transmise au <see cref="OptionsVM"/> singleton.</summary>
public partial class OptionsView : ContentView
{
    /// <summary>Session de l'onglet affiche (null quand la vue est masquee).</summary>
    [BindableProperty(PropertyChangedMethodName = nameof(OnSessionPropertyChanged))]
    public partial OptionsSession? Session { get; set; }

    /// <summary>VM type pour les bindings du gabarit des raccourcis.</summary>
    public OptionsVM ViewModel { get; }

    public OptionsView()
    {
        InitializeComponent();

        // Vue creee par le DocumentViewSelector de MainPage : pas d'injection par constructeur possible.
        ViewModel = Ioc.GetRequiredService<OptionsVM>();
        Body.BindingContext = ViewModel;
    }

    private static void OnSessionPropertyChanged(BindableObject bindable, object oldValue, object newValue)
        => ((OptionsView)bindable).ViewModel.Session = newValue as OptionsSession;
}
