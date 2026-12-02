using OneSignalDemo.Controls;
using OneSignalDemo.ViewModels;

namespace OneSignalDemo.Controls.Sections;

public partial class TriggersSection : ContentView
{
    private AppViewModel? _viewModel;
    private Page? _parentPage;

    public event EventHandler? InfoTapped;

    public TriggersSection()
    {
        InitializeComponent();
    }

    public void Initialize(AppViewModel viewModel, Page parentPage)
    {
        _viewModel = viewModel;
        _parentPage = parentPage;
        viewModel.TriggersList.CollectionChanged += (s, e) => RebuildList();
        RebuildList();
    }

    private void RebuildList()
    {
        TriggerListContainer.Children.Clear();
        var list = _viewModel?.TriggersList;

        bool hasTriggers = list != null && list.Count > 0;
        RemoveSelectedButton.IsVisible = hasTriggers;
        ClearAllButton.IsVisible = hasTriggers;

        if (!hasTriggers)
        {
            TriggerListContainer.Children.Add(EmptyLabel);
            return;
        }

        for (var i = 0; i < list!.Count; i++)
        {
            if (i > 0)
                TriggerListContainer.Children.Add(ListRows.Divider());
            var key = list[i].Key;
            TriggerListContainer.Children.Add(
                ListRows.Pair("triggers", key, list[i].Value, () => _viewModel?.RemoveTrigger(key))
            );
        }
    }

    private async void OnAddClicked(object? sender, EventArgs e)
    {
        if (_parentPage == null || _viewModel == null)
            return;

        var form = await DialogInputHelper.ShowPairInput(
            _parentPage,
            "Add Trigger",
            new DialogInputField
            {
                Key = "key",
                Placeholder = "Key",
                AutomationId = "trigger_key_input",
            },
            new DialogInputField
            {
                Key = "value",
                Placeholder = "Value",
                AutomationId = "trigger_value_input",
            },
            "Add"
        );

        if (
            form == null
            || !form.TryGetValue("key", out var key)
            || !form.TryGetValue("value", out var value)
            || string.IsNullOrEmpty(key)
            || string.IsNullOrEmpty(value)
        )
            return;
        _viewModel.AddTrigger(new KeyValuePair<string, string>(key, value));
    }

    private async void OnAddMultipleClicked(object? sender, EventArgs e)
    {
        if (_parentPage == null || _viewModel == null)
            return;
        var pairs = await MultiPairDialogHelper.Show(
            _parentPage,
            "Add Multiple Triggers",
            "Key",
            "Value"
        );
        if (pairs == null || pairs.Count == 0)
            return;
        _viewModel.AddTriggers(pairs);
    }

    private async void OnRemoveSelectedClicked(object? sender, EventArgs e)
    {
        if (_parentPage == null || _viewModel == null)
            return;
        var keys = _viewModel.TriggersList.Select(t => t.Key).ToList();
        var selected = await MultiPairDialogHelper.ShowMultiSelect(
            _parentPage,
            "Remove Triggers",
            keys
        );
        if (selected == null || selected.Count == 0)
            return;
        _viewModel.RemoveSelectedTriggers(selected);
    }

    private void OnClearAllClicked(object? sender, EventArgs e)
    {
        _viewModel?.ClearTriggers();
    }

    private void OnInfoTapped(object? sender, EventArgs e) => InfoTapped?.Invoke(this, e);
}
