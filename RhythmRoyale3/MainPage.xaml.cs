using RhythmRoyale3.ViewModels;

namespace RhythmRoyale3; // MUST match x:Class="RhythmRoyale3.MainPage"

public partial class MainPage : ContentPage
{
    public MainPage(MainPageViewModel vm)
    {
        InitializeComponent();     // will resolve once XAML is compiled
        BindingContext = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is RhythmRoyale3.ViewModels.MainPageViewModel vm)
        {
            await vm.RefreshLocationCommand.ExecuteAsync(null);   // initial populate
            if (!vm.IsMonitoring)
                await vm.StartZipMonitoringCommand.ExecuteAsync(null);
        }
    }

}
