using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Extensions;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Devices;

namespace OneSignalDemo.Controls;

public sealed class DialogInputField
{
    public required string Key { get; init; }
    public required string Placeholder { get; init; }
    public string? AutomationId { get; init; }
    public Keyboard Keyboard { get; init; } = Keyboard.Plain;
    public string? InitialValue { get; init; }

    /// <summary>The confirm action stays disabled until this field is filled.</summary>
    public bool Required { get; init; }

    /// <summary>3 lines tall, growing to 5 before it scrolls (JWT fields).</summary>
    public bool Multiline { get; init; }
}

/// <summary>Shared dialog chrome and inputs, per styles.md "Dialogs" and "Text Input Fields".</summary>
public static class DialogInputHelper
{
    private const double InputFontSize = 14;
    private const double InputLineHeight = 20;

    private static ResourceDictionary Resources => Application.Current!.Resources;

    private static readonly PopupOptions DefaultOptions = new()
    {
        CanBeDismissedByTappingOutsideOfPopup = true,
        PageOverlayColor = Colors.Black.WithAlpha(0.54f),
        Shape = new RoundRectangle
        {
            CornerRadius = 24,
            StrokeThickness = 0,
            Stroke = new SolidColorBrush(Colors.Transparent),
        },
        Shadow = null,
    };

    internal static PopupOptions DialogOptions => DefaultOptions;

    public static async Task<string?> ShowSingleInput(
        Page parentPage,
        string title,
        string placeholder,
        string confirmText,
        string? entryAutomationId = null,
        string? confirmAutomationId = null,
        Keyboard? keyboard = null
    )
    {
        var result = await ShowForm(
            parentPage,
            title,
            new[]
            {
                new DialogInputField
                {
                    Key = "value",
                    Placeholder = placeholder,
                    AutomationId = entryAutomationId,
                    Keyboard = keyboard ?? Keyboard.Plain,
                    Required = true,
                },
            },
            confirmText,
            confirmAutomationId ?? "singleinput_confirm_button"
        );
        return result != null && result.TryGetValue("value", out var value) ? value : null;
    }

    public static Task<Dictionary<string, string>?> ShowPairInput(
        Page parentPage,
        string title,
        DialogInputField firstField,
        DialogInputField secondField,
        string confirmText,
        string? confirmAutomationId = null
    )
    {
        var first = BuildInput(firstField);
        var second = BuildInput(secondField);

        var row = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Star },
            },
            ColumnSpacing = 8,
        };
        row.Add(first.View, 0);
        row.Add(second.View, 1);

        return ShowPopupAsync(
            parentPage,
            title,
            row,
            confirmText,
            confirmAutomationId ?? "singlepair_confirm_button",
            () =>
                new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    [firstField.Key] = first.Text,
                    [secondField.Key] = second.Text,
                }
        );
    }

    public static Task<Dictionary<string, string>?> ShowForm(
        Page parentPage,
        string title,
        IReadOnlyList<DialogInputField> fields,
        string confirmText,
        string? confirmAutomationId = null
    )
    {
        if (fields.Count == 0)
            return Task.FromResult<Dictionary<string, string>?>(null);

        var inputs = new Dictionary<string, DialogInput>(StringComparer.Ordinal);
        var contentStack = new VerticalStackLayout { Spacing = 12 };
        foreach (var field in fields)
        {
            var input = BuildInput(field);
            inputs[field.Key] = input;
            contentStack.Children.Add(input.View);
        }

        var required = fields.Where(f => f.Required).Select(f => inputs[f.Key]).ToList();
        return ShowPopupAsync(
            parentPage,
            title,
            contentStack,
            confirmText,
            confirmAutomationId,
            () =>
                inputs.ToDictionary(kvp => kvp.Key, kvp => kvp.Value.Text, StringComparer.Ordinal),
            required
        );
    }

    private static async Task<Dictionary<string, string>?> ShowPopupAsync(
        Page parentPage,
        string title,
        View content,
        string confirmText,
        string? confirmAutomationId,
        Func<Dictionary<string, string>> getResult,
        IReadOnlyList<DialogInput>? required = null
    )
    {
        var cancelButton = ActionButton("Cancel", isCancel: true);
        var confirmButton = ActionButton(confirmText, confirmAutomationId);

        if (required is { Count: > 0 })
        {
            void Validate() =>
                SetActionButtonEnabled(confirmButton, required.All(i => i.Text.Length > 0));
            foreach (var input in required)
                input.Input.TextChanged += (s, e) => Validate();
            Validate();
        }

        cancelButton.Clicked += async (s, e) => await parentPage.ClosePopupAsync();
        confirmButton.Clicked += async (s, e) => await parentPage.ClosePopupAsync(getResult());

        var result = await parentPage.ShowPopupAsync<Dictionary<string, string>>(
            BuildCard(parentPage, title, content, cancelButton, confirmButton),
            DefaultOptions
        );
        return result?.Result;
    }

    /// <summary>Title, content and a right-aligned action row with the shared dialog spacing.</summary>
    internal static View BuildCard(
        Page parentPage,
        string title,
        View content,
        params Button[] actions
    ) =>
        BuildCard(
            parentPage,
            new Label
            {
                Text = title,
                FontFamily = "GoogleSansFlexSemiBold",
                FontSize = 20,
            },
            content,
            actions
        );

    internal static View BuildCard(
        Page parentPage,
        View title,
        View content,
        params Button[] actions
    )
    {
        var actionRow = new HorizontalStackLayout
        {
            HorizontalOptions = LayoutOptions.End,
            Spacing = 8,
            Padding = new Thickness(20, 12),
        };
        foreach (var action in actions)
            actionRow.Children.Add(action);

        return new VerticalStackLayout
        {
            BackgroundColor = (Color)Resources["OsCardBackground"],
            WidthRequest = PopupContentWidth(parentPage),
            Children =
            {
                new VerticalStackLayout
                {
                    Padding = new Thickness(20, 20, 20, 0),
                    Spacing = 12,
                    Children = { title, content },
                },
                actionRow,
            },
        };
    }

    internal sealed record DialogInput(View View, InputView Input)
    {
        public string Text => Input.Text?.Trim() ?? string.Empty;
    }

    // Prediction and spellcheck stay off: iOS's QuickType strip eats vertical space above the
    // keyboard, and autocorrect mangles test input like `dotnet_ios`.
    internal static DialogInput BuildInput(DialogInputField field)
    {
        InputView input = field.Multiline
            ? new Editor
            {
                AutoSize = EditorAutoSizeOption.TextChanges,
                MinimumHeightRequest = InputLineHeight * 3,
                MaximumHeightRequest = InputLineHeight * 5,
            }
            : new Entry();
        input.Placeholder = field.Placeholder;
        input.Text = field.InitialValue;
        input.AutomationId = field.AutomationId ?? string.Empty;
        input.Keyboard = field.Keyboard;
        input.IsTextPredictionEnabled = false;
        input.IsSpellCheckEnabled = false;
        input.FontSize = InputFontSize;
        return new DialogInput(InputBorder(input), input);
    }

    /// <summary>Bordered text input: 1 osControlBorder, 2 osPrimary while focused, without a shift.</summary>
    internal static Border InputBorder(InputView input)
    {
        var idle = new Thickness(12, 10);
        var focused = new Thickness(11, 9);
        var border = new Border
        {
            Stroke = (Color)Resources["OsControlBorder"],
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 10 },
            Padding = idle,
            BackgroundColor = Colors.Transparent,
            Content = input,
        };
        input.Focused += (s, e) =>
        {
            border.Stroke = (Color)Resources["OsPrimary"];
            border.StrokeThickness = 2;
            border.Padding = focused;
        };
        input.Unfocused += (s, e) =>
        {
            border.Stroke = (Color)Resources["OsControlBorder"];
            border.StrokeThickness = 1;
            border.Padding = idle;
        };
        return border;
    }

    /// <summary>
    /// Radio or checkbox row per styles.md "Radio and Checkbox Rows": the control sits on the
    /// content edge and the whole row toggles it.
    /// </summary>
    internal static View ChoiceRow(View control, string label, Action onTap, double fontSize = 16)
    {
        var row = new Grid
        {
            Padding = new Thickness(0, 6),
            ColumnSpacing = 12,
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Auto },
                new ColumnDefinition { Width = GridLength.Star },
            },
        };
        control.VerticalOptions = LayoutOptions.Center;
        row.Add(control, 0);
        row.Add(
            new Label
            {
                Text = label,
                FontSize = fontSize,
                VerticalOptions = LayoutOptions.Center,
            },
            1
        );
        row.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(onTap) });
        return row;
    }

    internal static Button ActionButton(
        string text,
        string? automationId = null,
        bool isCancel = false
    ) =>
        new()
        {
            Text = text,
            Style = null,
            BackgroundColor = Colors.Transparent,
            TextColor = (Color)Resources[isCancel ? "OsGrey700" : "OsPrimary"],
            FontFamily = "GoogleSansFlexSemiBold",
            FontSize = 14,
            BorderWidth = 0,
            BorderColor = Colors.Transparent,
            Padding = new Thickness(12, 8),
            MinimumHeightRequest = 0,
            AutomationId = automationId ?? string.Empty,
        };

    internal static Button ActionButtonDisabled(string text, string? automationId = null)
    {
        var btn = ActionButton(text, automationId);
        SetActionButtonEnabled(btn, false);
        return btn;
    }

    internal static void SetActionButtonEnabled(Button btn, bool enabled)
    {
        btn.IsEnabled = enabled;
        btn.TextColor = (Color)Resources[enabled ? "OsPrimary" : "OsGrey500"];
    }

    internal static double PopupContentWidth(Page page)
    {
        var width =
            page.Width > 0
                ? page.Width
                : DeviceDisplay.Current.MainDisplayInfo.Width
                    / DeviceDisplay.Current.MainDisplayInfo.Density;
        return Math.Max(240, width - 32);
    }
}
