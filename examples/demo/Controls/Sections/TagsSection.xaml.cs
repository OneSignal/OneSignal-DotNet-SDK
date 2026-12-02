using OneSignalDemo.Controls;
using OneSignalDemo.ViewModels;

namespace OneSignalDemo.Controls.Sections;

public partial class TagsSection : ContentView
{
    private AppViewModel? _viewModel;
    private Page? _parentPage;

    public event EventHandler? InfoTapped;

    public TagsSection()
    {
        InitializeComponent();
    }

    public void Initialize(AppViewModel viewModel, Page parentPage)
    {
        _viewModel = viewModel;
        _parentPage = parentPage;
        viewModel.TagsList.CollectionChanged += (s, e) => RebuildList();
        viewModel.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(AppViewModel.IsLoading))
                RebuildList();
        };
        RebuildList();
    }

    private void RebuildList()
    {
        TagListContainer.Children.Clear();
        var list = _viewModel?.TagsList;

        RemoveSelectedButton.IsVisible = list != null && list.Count > 0;

        if (list == null || list.Count == 0)
        {
            if (_viewModel?.IsLoading == true)
                TagListContainer.Children.Add(new LoadingState("tags_loading"));
            else
                TagListContainer.Children.Add(EmptyLabel);
            return;
        }

        for (var i = 0; i < list.Count; i++)
        {
            if (i > 0)
                TagListContainer.Children.Add(ListRows.Divider());
            var key = list[i].Key;
            TagListContainer.Children.Add(
                ListRows.Pair("tags", key, list[i].Value, () => _viewModel?.RemoveTag(key))
            );
        }
    }

    private async void OnAddClicked(object? sender, EventArgs e)
    {
        if (_parentPage == null || _viewModel == null)
            return;

        var form = await DialogInputHelper.ShowPairInput(
            _parentPage,
            "Add Tag",
            new DialogInputField
            {
                Key = "key",
                Placeholder = "Key",
                AutomationId = "tag_key_input",
            },
            new DialogInputField
            {
                Key = "value",
                Placeholder = "Value",
                AutomationId = "tag_value_input",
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
        _viewModel.AddTag(new KeyValuePair<string, string>(key, value));
    }

    private async void OnAddMultipleClicked(object? sender, EventArgs e)
    {
        if (_parentPage == null || _viewModel == null)
            return;
        var pairs = await MultiPairDialogHelper.Show(
            _parentPage,
            "Add Multiple Tags",
            "Key",
            "Value"
        );
        if (pairs == null || pairs.Count == 0)
            return;
        _viewModel.AddTags(pairs);
    }

    private async void OnRemoveSelectedClicked(object? sender, EventArgs e)
    {
        if (_parentPage == null || _viewModel == null)
            return;
        var keys = _viewModel.TagsList.Select(t => t.Key).ToList();
        var selected = await MultiPairDialogHelper.ShowMultiSelect(
            _parentPage,
            "Remove Tags",
            keys
        );
        if (selected == null || selected.Count == 0)
            return;
        _viewModel.RemoveSelectedTags(selected);
    }

    private void OnInfoTapped(object? sender, EventArgs e) => InfoTapped?.Invoke(this, e);
}
