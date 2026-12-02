using MauiIcons.Core;
using MauiIcons.Material;

namespace OneSignalDemo.Controls;

/// <summary>
/// Read-only card row: label on the left, value on the right ("—" when unset), and with
/// <see cref="Copyable"/> a copy button while the value is set.
/// </summary>
public class CardKvRow : Grid
{
    public const string EmptyValue = "—";

    private const double CopyIconSize = 14;
    private const double CopyGap = 8;
    private const double MinTouchTarget = 48;

    public static readonly BindableProperty LabelProperty = BindableProperty.Create(
        nameof(Label),
        typeof(string),
        typeof(CardKvRow),
        "",
        propertyChanged: (b, _, v) =>
        {
            var row = (CardKvRow)b;
            row._label.Text = (string)v;
            SemanticProperties.SetDescription(row._copyButton, $"Copy {v}");
        }
    );

    public static readonly BindableProperty ValueProperty = BindableProperty.Create(
        nameof(Value),
        typeof(string),
        typeof(CardKvRow),
        null,
        propertyChanged: (b, _, _) => ((CardKvRow)b).Refresh()
    );

    public static readonly BindableProperty ValueAutomationIdProperty = BindableProperty.Create(
        nameof(ValueAutomationId),
        typeof(string),
        typeof(CardKvRow),
        null,
        propertyChanged: (b, _, v) => ((CardKvRow)b)._value.AutomationId = (string)v
    );

    public static readonly BindableProperty CopyableProperty = BindableProperty.Create(
        nameof(Copyable),
        typeof(bool),
        typeof(CardKvRow),
        false,
        propertyChanged: (b, _, _) => ((CardKvRow)b).Refresh()
    );

    private readonly Microsoft.Maui.Controls.Label _label;
    private readonly Microsoft.Maui.Controls.Label _value;
    private readonly ImageButton _copyButton;

    public CardKvRow()
    {
        MinimumHeightRequest = 24;
        // Margins carry the gaps: spacing would also apply around the copy column while it is hidden.
        ColumnSpacing = 0;
        ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });
        ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        _label = new Microsoft.Maui.Controls.Label
        {
            Style = (Style)Application.Current!.Resources["RowLabelStyle"],
            VerticalOptions = LayoutOptions.Center,
        };
        _value = new Microsoft.Maui.Controls.Label
        {
            Style = (Style)Application.Current.Resources["RowValueStyle"],
            HorizontalOptions = LayoutOptions.End,
            HorizontalTextAlignment = TextAlignment.End,
            VerticalOptions = LayoutOptions.Center,
            LineBreakMode = LineBreakMode.TailTruncation,
            MaxLines = 1,
            Margin = new Thickness(12, 0, 0, 0),
        };

        // A 48 target whose negative margins shrink its layout size to the 14 glyph, so the
        // row stays 24 tall and the glyph lines up with the card's right padding.
        var hInset = (MinTouchTarget - CopyIconSize) / 2;
        var vInset = (MinTouchTarget - 24) / 2;
        _copyButton = new ImageButton
        {
            Source = MaterialIcons.ContentCopy.ToImageSource(
                (Color)Application.Current.Resources["OsGrey600"],
                CopyIconSize
            ),
            Aspect = Aspect.Center,
            WidthRequest = MinTouchTarget,
            HeightRequest = MinTouchTarget,
            Padding = 0,
            BackgroundColor = Colors.Transparent,
            Margin = new Thickness(CopyGap - hInset, -vInset, -hInset, -vInset),
            VerticalOptions = LayoutOptions.Center,
            IsVisible = false,
        };
        _copyButton.Clicked += OnCopyClicked;

        this.Add(_label, 0);
        this.Add(_value, 1);
        this.Add(_copyButton, 2);
        Refresh();
    }

    public string Label
    {
        get => (string)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public string? Value
    {
        get => (string?)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public string? ValueAutomationId
    {
        get => (string?)GetValue(ValueAutomationIdProperty);
        set => SetValue(ValueAutomationIdProperty, value);
    }

    public bool Copyable
    {
        get => (bool)GetValue(CopyableProperty);
        set => SetValue(CopyableProperty, value);
    }

    private bool HasValue => !string.IsNullOrEmpty(Value) && Value != EmptyValue;

    private void Refresh()
    {
        var resources = Application.Current!.Resources;
        _value.Text = HasValue ? Value : EmptyValue;
        _value.TextColor = (Color)resources[HasValue ? "OsGrey700" : "OsGrey500"];
        _copyButton.IsVisible = Copyable && HasValue;
    }

    private async void OnCopyClicked(object? sender, EventArgs e)
    {
        if (!HasValue)
            return;
        await Clipboard.Default.SetTextAsync(Value);
        // Android 13+ shows its own clipboard confirmation, which a snackbar would cover.
        if (!OperatingSystem.IsAndroidVersionAtLeast(33))
            await DemoSnackbar.Show($"Copied {Label}");
    }
}
