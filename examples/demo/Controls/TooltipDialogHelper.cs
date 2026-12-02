using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Extensions;
using OneSignalDemo.Services;

namespace OneSignalDemo.Controls;

public static class TooltipDialogHelper
{
    public static async Task Show(Page parentPage, TooltipData tooltip)
    {
        var okButton = DialogInputHelper.ActionButton("OK", "tooltip_ok_button");
        okButton.Clicked += async (s, e) => await parentPage.ClosePopupAsync();

        var grey = (Color)Application.Current!.Resources["OsGrey600"];
        var contentStack = new VerticalStackLayout { Spacing = 8 };
        contentStack.Children.Add(
            new Label
            {
                Text = tooltip.Description,
                FontSize = 14,
                TextColor = grey,
                AutomationId = "tooltip_description",
            }
        );

        if (tooltip.Options is { Count: > 0 })
        {
            foreach (var option in tooltip.Options)
            {
                contentStack.Children.Add(
                    new Label
                    {
                        Text = option.Name,
                        FontSize = 14,
                        FontFamily = "GoogleSansFlexSemiBold",
                    }
                );
                contentStack.Children.Add(
                    new Label
                    {
                        Text = option.Description,
                        FontSize = 13,
                        TextColor = grey,
                        Margin = new Thickness(0, 0, 0, 4),
                    }
                );
            }
        }

        var card = DialogInputHelper.BuildCard(
            parentPage,
            new Label
            {
                Text = tooltip.Title,
                FontFamily = "GoogleSansFlexSemiBold",
                FontSize = 20,
                AutomationId = "tooltip_title",
            },
            new ScrollView { MaximumHeightRequest = 400, Content = contentStack },
            okButton
        );

        await parentPage.ShowPopupAsync(card, DialogInputHelper.DialogOptions);
    }
}
