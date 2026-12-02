using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Extensions;
using OneSignalDemo.Controls;
using OneSignalDemo.ViewModels;

namespace OneSignalDemo.Controls.Sections;

public partial class OutcomesSection : ContentView
{
    private AppViewModel? _viewModel;
    private Page? _parentPage;

    public event EventHandler? InfoTapped;

    public OutcomesSection()
    {
        InitializeComponent();
    }

    public void Initialize(AppViewModel viewModel, Page parentPage)
    {
        _viewModel = viewModel;
        _parentPage = parentPage;
    }

    private async void OnSendOutcomeClicked(object? sender, EventArgs e)
    {
        if (_parentPage == null || _viewModel == null)
            return;

        const string group = "outcome_type";
        var radioNormal = new RadioButton
        {
            GroupName = group,
            IsChecked = true,
            AutomationId = "outcome_type_normal_radio",
        };
        var radioUnique = new RadioButton
        {
            GroupName = group,
            AutomationId = "outcome_type_unique_radio",
        };
        var radioWithValue = new RadioButton
        {
            GroupName = group,
            AutomationId = "outcome_type_value_radio",
        };

        var nameInput = DialogInputHelper.BuildInput(
            new DialogInputField
            {
                Key = "name",
                Placeholder = "Outcome Name",
                AutomationId = "outcome_name_input",
            }
        );
        var value = DialogInputHelper.BuildInput(
            new DialogInputField
            {
                Key = "value",
                Placeholder = "Value",
                Keyboard = Keyboard.Numeric,
                AutomationId = "outcome_value_input",
            }
        );
        var nameEntry = nameInput.Input;
        var valueEntry = value.Input;
        var valueContainer = value.View;
        valueContainer.IsVisible = false;

        radioWithValue.CheckedChanged += (s, e2) => valueContainer.IsVisible = e2.Value;
        radioNormal.CheckedChanged += (s, e2) =>
        {
            if (e2.Value)
                valueContainer.IsVisible = false;
        };
        radioUnique.CheckedChanged += (s, e2) =>
        {
            if (e2.Value)
                valueContainer.IsVisible = false;
        };

        var cancelButton = DialogInputHelper.ActionButton("Cancel", isCancel: true);
        var sendButton = DialogInputHelper.ActionButton("Send", "outcome_send_button");

        string? outcomeType = null;
        string? name = null;
        string? valueStr = null;

        cancelButton.Clicked += async (s, e2) => await _parentPage.ClosePopupAsync();
        sendButton.Clicked += async (s, e2) =>
        {
            outcomeType =
                radioWithValue.IsChecked ? "Outcome with Value"
                : radioUnique.IsChecked ? "Unique Outcome"
                : "Normal Outcome";
            name = nameEntry.Text?.Trim();
            valueStr = valueEntry.Text?.Trim();
            await _parentPage.ClosePopupAsync();
        };

        var content = DialogInputHelper.BuildCard(
            _parentPage,
            "Send Outcome",
            new VerticalStackLayout
            {
                Spacing = 12,
                Children =
                {
                    new VerticalStackLayout
                    {
                        Children =
                        {
                            DialogInputHelper.ChoiceRow(radioNormal, "Normal Outcome", () =>
                                radioNormal.IsChecked = true
                            ),
                            DialogInputHelper.ChoiceRow(radioUnique, "Unique Outcome", () =>
                                radioUnique.IsChecked = true
                            ),
                            DialogInputHelper.ChoiceRow(radioWithValue, "Outcome with Value", () =>
                                radioWithValue.IsChecked = true
                            ),
                        },
                    },
                    nameInput.View,
                    valueContainer,
                },
            },
            cancelButton,
            sendButton
        );

        await _parentPage.ShowPopupAsync(content, DialogInputHelper.DialogOptions);

        if (string.IsNullOrEmpty(outcomeType) || string.IsNullOrEmpty(name))
            return;

        string toastMessage;
        if (outcomeType == "Outcome with Value")
        {
            if (!float.TryParse(valueStr, out float val))
                return;
            _viewModel.SendOutcomeWithValue(name, val);
            toastMessage = $"Outcome sent: {name} = {val}";
        }
        else if (outcomeType == "Unique Outcome")
        {
            _viewModel.SendUniqueOutcome(name);
            toastMessage = $"Unique outcome sent: {name}";
        }
        else
        {
            _viewModel.SendOutcome(name);
            toastMessage = $"Outcome sent: {name}";
        }

        await DemoSnackbar.Show(toastMessage);
    }

    private void OnInfoTapped(object? sender, EventArgs e) => InfoTapped?.Invoke(this, e);
}
