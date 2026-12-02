using MauiIcons.Core;
using MauiIcons.Material;

namespace OneSignalDemo.Controls;

/// <summary>List items inside a card, per styles.md "List Items".</summary>
public static class ListRows
{
    private const double RemoveIconSize = 16;
    private const double MinTouchTarget = 48;

    private static ResourceDictionary Resources => Application.Current!.Resources;

    // 5 above and 1 below: the row above ends in descender space and the row below starts with
    // ascender space, so this split reads as even.
    public static BoxView Divider() =>
        new()
        {
            HeightRequest = 1,
            Color = (Color)Resources["OsDivider"],
            Margin = new Thickness(0, 5, 0, 1),
        };

    public static View Pair(string sectionKey, string key, string value, Action? onRemove = null)
    {
        var text = new VerticalStackLayout
        {
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                new Label
                {
                    Text = key,
                    Style = (Style)Resources["RowLabelStyle"],
                    AutomationId = $"{sectionKey}_pair_key_{key}",
                },
                new Label
                {
                    Text = value,
                    Style = (Style)Resources["BodySmallStyle"],
                    AutomationId = $"{sectionKey}_pair_value_{key}",
                },
            },
        };
        return Row(
            text,
            onRemove == null ? null : RemoveButton($"{sectionKey}_remove_{key}", onRemove)
        );
    }

    public static View Single(string sectionKey, string value, Action onRemove) =>
        Row(
            new Label
            {
                Text = value,
                Style = (Style)Resources["BodyMediumStyle"],
                VerticalOptions = LayoutOptions.Center,
                AutomationId = $"{sectionKey}_value_{value}",
            },
            RemoveButton($"{sectionKey}_remove_{value}", onRemove)
        );

    public static Label MoreLink(int hiddenCount, Action onTap)
    {
        var label = new Label
        {
            Text = $"{hiddenCount} more",
            FontFamily = "GoogleSansFlexMedium",
            FontSize = 14,
            TextColor = (Color)Resources["OsPrimary"],
            Padding = new Thickness(0, 4),
        };
        label.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(onTap) });
        return label;
    }

    private static View Row(View content, View? trailing)
    {
        if (trailing == null)
            return content;
        var row = new Grid
        {
            ColumnSpacing = 12,
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Auto },
            },
        };
        row.Add(content, 0);
        row.Add(trailing, 1);
        return row;
    }

    // Negative margins shrink the 48 target's layout size to the 16 glyph so rows stay compact
    // and the glyph lines up with the card edge.
    private static ImageButton RemoveButton(string automationId, Action onRemove)
    {
        var inset = (MinTouchTarget - RemoveIconSize) / 2;
        var button = new ImageButton
        {
            Source = MaterialIcons.Close.ToImageSource(
                (Color)Resources["OsGrey600"],
                RemoveIconSize
            ),
            Aspect = Aspect.Center,
            WidthRequest = MinTouchTarget,
            HeightRequest = MinTouchTarget,
            Padding = 0,
            Margin = new Thickness(-inset),
            BackgroundColor = Colors.Transparent,
            VerticalOptions = LayoutOptions.Center,
            AutomationId = automationId,
        };
        button.Clicked += (s, e) => onRemove();
        return button;
    }
}
