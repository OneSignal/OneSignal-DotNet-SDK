using OneSignalDemo.Controls;
using OneSignalDemo.ViewModels;

namespace OneSignalDemo.Controls.Sections;

public partial class LocationSection : ContentView
{
    private AppViewModel? _viewModel;

    public event EventHandler? InfoTapped;

    public LocationSection()
    {
        InitializeComponent();
    }

    public void Initialize(AppViewModel viewModel)
    {
        _viewModel = viewModel;
        LocationSharedRow.IsToggled = viewModel.LocationShared;

        viewModel.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(AppViewModel.LocationShared))
                LocationSharedRow.IsToggled = viewModel.LocationShared;
        };
    }

    private void OnLocationSharedToggled(object? sender, ToggledEventArgs e) =>
        _viewModel?.SetLocationSharedValue(e.Value);

    private void OnPromptLocationClicked(object? sender, EventArgs e)
    {
        _viewModel?.PromptLocation();
    }

    private async void OnCheckLocationSharedClicked(object? sender, EventArgs e)
    {
        if (_viewModel == null)
            return;
        var shared = _viewModel.LocationShared;
        await DemoSnackbar.Show($"Location shared: {shared.ToString().ToLower()}");
    }

    private void OnInfoTapped(object? sender, EventArgs e) => InfoTapped?.Invoke(this, e);
}
