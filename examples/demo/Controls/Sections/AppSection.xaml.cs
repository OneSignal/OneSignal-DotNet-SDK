using OneSignalDemo.ViewModels;

namespace OneSignalDemo.Controls.Sections;

public partial class AppSection : ContentView
{
    private AppViewModel? _viewModel;

    public AppSection()
    {
        InitializeComponent();
    }

    public void Initialize(AppViewModel viewModel)
    {
        _viewModel = viewModel;

        SetAppId(viewModel.AppId);
        ConsentRequiredRow.IsToggled = viewModel.ConsentRequired;
        UpdatePrivacyConsentVisibility(viewModel.ConsentRequired);
        PrivacyConsentRow.IsToggled = viewModel.PrivacyConsentGiven;

        viewModel.PropertyChanged += (s, e) =>
        {
            switch (e.PropertyName)
            {
                case nameof(AppViewModel.AppId):
                    SetAppId(viewModel.AppId);
                    break;
                case nameof(AppViewModel.ConsentRequired):
                    ConsentRequiredRow.IsToggled = viewModel.ConsentRequired;
                    UpdatePrivacyConsentVisibility(viewModel.ConsentRequired);
                    break;
                case nameof(AppViewModel.PrivacyConsentGiven):
                    PrivacyConsentRow.IsToggled = viewModel.PrivacyConsentGiven;
                    break;
            }
        };
    }

    private void SetAppId(string appId)
    {
        AppIdRow.Value = appId;
        GuidanceBanner.IsVisible = appId == MauiProgram.DefaultAppId;
    }

    private void UpdatePrivacyConsentVisibility(bool consentRequired)
    {
        ConsentDivider.IsVisible = consentRequired;
        PrivacyConsentRow.IsVisible = consentRequired;
    }

    private void OnConsentRequiredToggled(object? sender, ToggledEventArgs e)
    {
        _viewModel?.SetConsentRequired(e.Value);
        UpdatePrivacyConsentVisibility(e.Value);
    }

    private void OnPrivacyConsentToggled(object? sender, ToggledEventArgs e) =>
        _viewModel?.SetConsentGiven(e.Value);

    private async void OnCreateAppTapped(object? sender, TappedEventArgs e) =>
        await Launcher.OpenAsync("https://onesignal.com");
}
