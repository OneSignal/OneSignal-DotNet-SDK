using OneSignalDemo.ViewModels;

namespace OneSignalDemo.Controls.Sections;

public partial class InAppSection : ContentView
{
    private AppViewModel? _viewModel;

    public event EventHandler? InfoTapped;

    public InAppSection()
    {
        InitializeComponent();
    }

    public void Initialize(AppViewModel viewModel)
    {
        _viewModel = viewModel;
        IamPausedRow.IsToggled = viewModel.InAppMessagesPaused;

        viewModel.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(AppViewModel.InAppMessagesPaused))
                IamPausedRow.IsToggled = viewModel.InAppMessagesPaused;
        };
    }

    private void OnIamPausedToggled(object? sender, ToggledEventArgs e) =>
        _viewModel?.SetIamPaused(e.Value);

    private void OnInfoTapped(object? sender, EventArgs e) => InfoTapped?.Invoke(this, e);
}
