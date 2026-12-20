using CommunityToolkit.Maui;
using Querify.Core.Models.Packages;
using Querify.ViewModels.Pages.Documents;

namespace Querify.Views.Pages.Documents;

/// <summary>Onglet du gestionnaire de packages ; <see cref="Session"/> est transmise au <see cref="PackageManagerVM"/> singleton.</summary>
public partial class PackageManagerView : ContentView
{
    /// <summary>Session de l'onglet affiche (null quand la vue est masquee).</summary>
    [BindableProperty(PropertyChangedMethodName = nameof(OnSessionPropertyChanged))]
    public partial PackageManagerSession? Session { get; set; }

    /// <summary>VM type pour les bindings du gabarit des packages.</summary>
    public PackageManagerVM ViewModel { get; }

    public PackageManagerView()
    {
        InitializeComponent();

        // Vue creee par le DocumentViewSelector de MainPage : pas d'injection par constructeur possible.
        ViewModel = Ioc.GetRequiredService<PackageManagerVM>();
        Body.BindingContext = ViewModel;
    }

    private static void OnSessionPropertyChanged(BindableObject bindable, object oldValue, object newValue)
        => ((PackageManagerView)bindable).ViewModel.Session = newValue as PackageManagerSession;
}
