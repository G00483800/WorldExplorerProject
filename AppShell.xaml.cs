using WorldExplorer.Pages;

namespace WorldExplorer;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        // Register the detail page route so CountriesPage can navigate to it with a parameter.
        Routing.RegisterRoute(nameof(CountryDetailPage), typeof(CountryDetailPage));
    }
}
