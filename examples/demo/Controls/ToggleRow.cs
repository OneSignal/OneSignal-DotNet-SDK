namespace OneSignalDemo.Controls;

/// <summary>Label, optional description and a switch, per styles.md "Toggle Row".</summary>
public class ToggleRow : Grid
{
    public static readonly BindableProperty LabelProperty = BindableProperty.Create(
        nameof(Label),
        typeof(string),
        typeof(ToggleRow),
        "",
        propertyChanged: (b, _, v) => ((ToggleRow)b)._label.Text = (string)v
    );

    public static readonly BindableProperty DescriptionProperty = BindableProperty.Create(
        nameof(Description),
        typeof(string),
        typeof(ToggleRow),
        null,
        propertyChanged: (b, _, v) =>
        {
            var row = (ToggleRow)b;
            row._description.Text = (string?)v;
            row._description.IsVisible = !string.IsNullOrEmpty((string?)v);
        }
    );

    public static readonly BindableProperty IsToggledProperty = BindableProperty.Create(
        nameof(IsToggled),
        typeof(bool),
        typeof(ToggleRow),
        false,
        BindingMode.TwoWay,
        propertyChanged: (b, _, v) => ((ToggleRow)b)._switch.IsToggled = (bool)v
    );

    public static readonly BindableProperty SwitchAutomationIdProperty = BindableProperty.Create(
        nameof(SwitchAutomationId),
        typeof(string),
        typeof(ToggleRow),
        null,
        propertyChanged: (b, _, v) => ((ToggleRow)b)._switch.AutomationId = (string)v
    );

    private readonly Microsoft.Maui.Controls.Label _label;
    private readonly Microsoft.Maui.Controls.Label _description;
    private readonly Switch _switch;

    public event EventHandler<ToggledEventArgs>? Toggled;

    public ToggleRow()
    {
        Padding = new Thickness(0, 4);
        ColumnSpacing = 12;
        ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });
        ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var resources = Application.Current!.Resources;
        _label = new Microsoft.Maui.Controls.Label { Style = (Style)resources["RowLabelStyle"] };
        _description = new Microsoft.Maui.Controls.Label
        {
            Style = (Style)resources["BodySmallStyle"],
            IsVisible = false,
        };
        _switch = new Switch
        {
            VerticalOptions = LayoutOptions.Center,
            // Android's Switch reserves a 48 tall touch target; let it overlap the row padding.
            Margin = DeviceInfo.Platform == DevicePlatform.Android ? new Thickness(0, -12) : 0,
        };
        _switch.Toggled += (s, e) =>
        {
            if (IsToggled == e.Value)
                return;
            IsToggled = e.Value;
            Toggled?.Invoke(this, e);
        };

        this.Add(
            new VerticalStackLayout
            {
                Spacing = 2,
                VerticalOptions = LayoutOptions.Center,
                Children = { _label, _description },
            },
            0
        );
        this.Add(_switch, 1);
    }

    public string Label
    {
        get => (string)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public string? Description
    {
        get => (string?)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    public bool IsToggled
    {
        get => (bool)GetValue(IsToggledProperty);
        set => SetValue(IsToggledProperty, value);
    }

    public string? SwitchAutomationId
    {
        get => (string?)GetValue(SwitchAutomationIdProperty);
        set => SetValue(SwitchAutomationIdProperty, value);
    }

    public bool IsSwitchEnabled
    {
        get => _switch.IsEnabled;
        set
        {
            _switch.IsEnabled = value;
            _label.Opacity = value ? 1 : 0.45;
            _description.Opacity = value ? 1 : 0.55;
        }
    }
}
