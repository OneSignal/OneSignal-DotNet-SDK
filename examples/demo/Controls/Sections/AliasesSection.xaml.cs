using System.Collections.Specialized;
using OneSignalDemo.Controls;
using OneSignalDemo.ViewModels;

namespace OneSignalDemo.Controls.Sections;

public partial class AliasesSection : ContentView
{
    private AppViewModel? _viewModel;
    private Page? _parentPage;

    public event EventHandler? InfoTapped;

    public AliasesSection()
    {
        InitializeComponent();
    }

    public void Initialize(AppViewModel viewModel, Page parentPage)
    {
        _viewModel = viewModel;
        _parentPage = parentPage;

        viewModel.AliasesList.CollectionChanged += (s, e) => RebuildList();
        viewModel.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(AppViewModel.IsLoading))
                RebuildList();
        };
        RebuildList();
    }

    private void RebuildList()
    {
        AliasListContainer.Children.Clear();
        var list = _viewModel?.AliasesList;

        if (list == null || list.Count == 0)
        {
            if (_viewModel?.IsLoading == true)
                AliasListContainer.Children.Add(new LoadingState("aliases_loading"));
            else
                AliasListContainer.Children.Add(EmptyLabel);
            return;
        }

        for (var i = 0; i < list.Count; i++)
        {
            if (i > 0)
                AliasListContainer.Children.Add(ListRows.Divider());
            var key = list[i].Key;
            AliasListContainer.Children.Add(ListRows.Pair("aliases", key, list[i].Value));
        }
    }

    private async void OnAddClicked(object? sender, EventArgs e)
    {
        if (_parentPage == null || _viewModel == null)
            return;

        var form = await DialogInputHelper.ShowPairInput(
            _parentPage,
            "Add Alias",
            new DialogInputField
            {
                Key = "label",
                Placeholder = "Label",
                AutomationId = "alias_label_input",
            },
            new DialogInputField
            {
                Key = "id",
                Placeholder = "ID",
                AutomationId = "alias_id_input",
            },
            "Add"
        );

        if (
            form == null
            || !form.TryGetValue("label", out var label)
            || !form.TryGetValue("id", out var id)
            || string.IsNullOrEmpty(label)
            || string.IsNullOrEmpty(id)
        )
            return;

        _viewModel.AddAlias(new KeyValuePair<string, string>(label, id));
    }

    private async void OnAddMultipleClicked(object? sender, EventArgs e)
    {
        if (_parentPage == null || _viewModel == null)
            return;
        var pairs = await ShowMultiPairDialog("Add Multiple Aliases", "Label", "ID");
        if (pairs == null || pairs.Count == 0)
            return;

        _viewModel.AddAliases(pairs);
    }

    private async Task<Dictionary<string, string>?> ShowMultiPairDialog(
        string title,
        string keyLabel,
        string valueLabel
    )
    {
        if (_parentPage == null)
            return null;
        return await MultiPairDialogHelper.Show(_parentPage, title, keyLabel, valueLabel);
    }

    private void OnInfoTapped(object? sender, EventArgs e) => InfoTapped?.Invoke(this, e);
}
