using Microsoft.Extensions.DependencyInjection;

namespace BudApka
{
    public partial class App : Application
    {
        internal const string ThemePreferenceKey = "budapka-theme";

        public App()
        {
            InitializeComponent();
            UserAppTheme =
                Microsoft.Maui.Storage.Preferences.Default.Get(ThemePreferenceKey, "light") == "dark"
                    ? AppTheme.Dark
                    : AppTheme.Light;
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            return new Window(new AppShell());
        }
    }
}
