using CommunityToolkit.Maui;
using CommunityToolkit.Maui.Extensions;
using MauiIcons.Core;
using MauiIcons.Material;

namespace OneSignalDemo.Controls;

public static class MultiPairDialogHelper
{
    public static async Task<Dictionary<string, string>?> Show(
        Page parentPage,
        string title,
        string keyPlaceholder,
        string valuePlaceholder
    )
    {
        var resources = Application.Current!.Resources;
        var rows = new List<(InputView Key, InputView Value)>();
        var rowsContainer = new VerticalStackLayout { Spacing = 0 };

        void AddRow()
        {
            if (rowsContainer.Children.Count > 0)
                rowsContainer.Children.Add(
                    new BoxView
                    {
                        HeightRequest = 1,
                        Color = (Color)resources["OsDivider"],
                        Margin = new Thickness(0, 6),
                    }
                );

            var key = DialogInputHelper.BuildInput(
                new DialogInputField
                {
                    Key = "key",
                    Placeholder = keyPlaceholder,
                    AutomationId = $"multipair_key_{rows.Count}",
                }
            );
            var value = DialogInputHelper.BuildInput(
                new DialogInputField
                {
                    Key = "value",
                    Placeholder = valuePlaceholder,
                    AutomationId = $"multipair_value_{rows.Count}",
                }
            );
            var capturedRow = (key.Input, value.Input);
            rows.Add(capturedRow);
            foreach (var input in new[] { key.Input, value.Input })
                input.TextChanged += (s, e) => Validate();

            var deleteButton = new ImageButton
            {
                Source = MaterialIcons.Close.ToImageSource((Color)resources["OsGrey600"], 18),
                Aspect = Aspect.Center,
                BackgroundColor = Colors.Transparent,
                WidthRequest = 36,
                HeightRequest = 36,
                Padding = 0,
            };

            var rowGrid = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition { Width = GridLength.Star },
                    new ColumnDefinition { Width = GridLength.Star },
                    new ColumnDefinition { Width = GridLength.Auto },
                },
                ColumnSpacing = 8,
            };

            rowGrid.Children.Add(key.View);
            Grid.SetColumn(value.View, 1);
            rowGrid.Children.Add(value.View);
            Grid.SetColumn(deleteButton, 2);
            rowGrid.Children.Add(deleteButton);

            deleteButton.Clicked += (s, e) =>
            {
                if (rows.Count <= 1)
                    return;
                rows.Remove(capturedRow);
                var idx = rowsContainer.Children.IndexOf(rowGrid);
                if (idx > 0 && rowsContainer.Children[idx - 1] is BoxView divider)
                    rowsContainer.Children.Remove(divider);
                rowsContainer.Children.Remove(rowGrid);
                UpdateDeleteButtons();
                Validate();
            };

            rowsContainer.Children.Add(rowGrid);
            UpdateDeleteButtons();
            Validate();
        }

        var addRowButton = new Button
        {
            Text = "+ Add Row",
            Style = null,
            BackgroundColor = Colors.Transparent,
            TextColor = (Color)resources["OsPrimary"],
            FontFamily = "GoogleSansFlexMedium",
            FontSize = 14,
            HorizontalOptions = LayoutOptions.Center,
            Padding = new Thickness(12, 8),
            AutomationId = "multipair_add_row_button",
        };

        var cancelButton = DialogInputHelper.ActionButton(
            "Cancel",
            "multipair_cancel_button",
            isCancel: true
        );
        var addAllButton = DialogInputHelper.ActionButton("Add All", "multipair_confirm_button");

        // Delete buttons hide while only one row is left.
        void UpdateDeleteButtons()
        {
            foreach (var grid in rowsContainer.Children.OfType<Grid>())
                ((View)grid.Children[2]).IsVisible = rows.Count > 1;
        }

        void Validate() =>
            DialogInputHelper.SetActionButtonEnabled(
                addAllButton,
                rows.All(r =>
                    !string.IsNullOrWhiteSpace(r.Key.Text)
                    && !string.IsNullOrWhiteSpace(r.Value.Text)
                )
            );

        AddRow();

        addRowButton.Clicked += (s, e) => AddRow();
        cancelButton.Clicked += async (s, e) => await parentPage.ClosePopupAsync();

        addAllButton.Clicked += async (s, e) =>
        {
            var result = new Dictionary<string, string>();
            foreach (var (key, value) in rows)
            {
                var k = key.Text?.Trim() ?? "";
                var v = value.Text?.Trim() ?? "";
                if (!string.IsNullOrEmpty(k))
                    result[k] = v;
            }
            // Always close with a non-null dictionary; empty-input semantics
            // are handled by callers checking `pairs.Count == 0`. Mirrors
            // the singlepair flow in DialogInputHelper.ShowPopupAsync.
            await parentPage.ClosePopupAsync(result);
        };

        var content = DialogInputHelper.BuildCard(
            parentPage,
            title,
            new VerticalStackLayout
            {
                Children =
                {
                    new ScrollView { MaximumHeightRequest = 300, Content = rowsContainer },
                    addRowButton,
                },
            },
            cancelButton,
            addAllButton
        );

        var result2 = await parentPage.ShowPopupAsync<Dictionary<string, string>>(
            content,
            DialogInputHelper.DialogOptions
        );
        return result2?.Result;
    }

    public static async Task<List<string>?> ShowMultiSelect(
        Page parentPage,
        string title,
        IEnumerable<string> keys
    )
    {
        var checkboxes = new List<(CheckBox Box, string Key)>();
        var itemsLayout = new VerticalStackLayout();

        foreach (var key in keys)
        {
            var cb = new CheckBox
            {
                Color = (Color)Application.Current!.Resources["OsPrimary"],
                AutomationId = $"remove_checkbox_{key}",
            };
            checkboxes.Add((cb, key));
            itemsLayout.Children.Add(
                DialogInputHelper.ChoiceRow(cb, key, () => cb.IsChecked = !cb.IsChecked)
            );
        }

        var cancelButton = DialogInputHelper.ActionButton(
            "Cancel",
            "multiselect_cancel_button",
            isCancel: true
        );
        var removeButton = DialogInputHelper.ActionButtonDisabled(
            "Remove (0)",
            "multiselect_confirm_button"
        );

        void UpdateButton()
        {
            var count = checkboxes.Count(c => c.Box.IsChecked);
            removeButton.Text = $"Remove ({count})";
            DialogInputHelper.SetActionButtonEnabled(removeButton, count > 0);
        }

        foreach (var (cb, _) in checkboxes)
            cb.CheckedChanged += (s, e) => UpdateButton();

        cancelButton.Clicked += async (s, e) => await parentPage.ClosePopupAsync();

        removeButton.Clicked += async (s, e) =>
        {
            var selected = checkboxes.Where(c => c.Box.IsChecked).Select(c => c.Key).ToList();
            await parentPage.ClosePopupAsync(selected);
        };

        var content = DialogInputHelper.BuildCard(
            parentPage,
            title,
            new ScrollView { MaximumHeightRequest = 300, Content = itemsLayout },
            cancelButton,
            removeButton
        );

        var result = await parentPage.ShowPopupAsync<List<string>>(
            content,
            DialogInputHelper.DialogOptions
        );
        return result?.Result;
    }
}
