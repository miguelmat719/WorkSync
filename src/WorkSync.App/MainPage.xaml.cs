using WorkSync.App.ViewModels;

namespace WorkSync.App;

public partial class MainPage : ContentPage
{
    private readonly MainViewModel _viewModel;
    private bool _startupSyncDone;

    public MainPage(MainViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadCommand.ExecuteAsync(null);

        if (!_startupSyncDone)
        {
            _startupSyncDone = true;
            await _viewModel.AutoSyncAsync("app start");
        }
    }
}