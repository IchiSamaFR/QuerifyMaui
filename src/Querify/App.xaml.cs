using Querify.Services.Dashboards;
using Querify.ViewModels.Pages;
using Querify.Views.Controls.TitleBars;

namespace Querify
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();

            // Palette calquee sur le theme Dark de WPF UI uniquement
            UserAppTheme = AppTheme.Dark;
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            var window = new Window(Ioc.GetRequiredService<AppShell>()) { TitleBar = new AppTitleBar() };
            var main = Ioc.GetRequiredService<MainVM>();

#if WINDOWS
            // Confirme les onglets modifies puis les memorise ; « Annuler » garde la fenetre ouverte.
            WinUI.WindowCloseGuard.Attach(window, main.TryCloseAsync);
#endif

            // Premiere ouverture d'un dashboard : DLL et vues prechauffees une fois l'application affichee.
            // (Window.Created ne se declenchait pas ici : lance directement, le delai laisse la fenetre s'afficher.)
            DashboardWarmup.Start(Dispatcher);

            return window;
        }
    }
}