using Microsoft.Extensions.DependencyInjection;

namespace RhythmRoyale3;

public partial class App : Application
{
    public App(IServiceProvider services)
    {
        InitializeComponent();
        MainPage = new NavigationPage(services.GetRequiredService<MainPage>());
    }
}
