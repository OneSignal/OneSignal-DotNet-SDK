using OneSignalDemo.Controls;
using OneSignalDemo.ViewModels;

namespace OneSignalDemo.Controls.Sections;

public partial class SmsSection : ContentView
{
    private AppViewModel? _viewModel;
    private Page? _parentPage;
    private bool _expanded;
    private const int CollapseThreshold = 5;

    public event EventHandler? InfoTapped;

    public SmsSection()
    {
        InitializeComponent();
    }

    public void Initialize(AppViewModel viewModel, Page parentPage)
    {
        _viewModel = viewModel;
        _parentPage = parentPage;
        viewModel.SmsNumbersList.CollectionChanged += (s, e) => RebuildList();
        viewModel.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(AppViewModel.IsLoading))
                RebuildList();
        };
        RebuildList();
    }

    private void RebuildList()
    {
        SmsListContainer.Children.Clear();
        var list = _viewModel?.SmsNumbersList;

        if (list == null || list.Count == 0)
        {
            if (_viewModel?.IsLoading == true)
                SmsListContainer.Children.Add(new LoadingState("sms_loading"));
            else
                SmsListContainer.Children.Add(EmptyLabel);
            return;
        }

        var displayList =
            (!_expanded && list.Count > CollapseThreshold)
                ? list.Take(CollapseThreshold).ToList()
                : list.ToList();

        for (var i = 0; i < displayList.Count; i++)
        {
            if (i > 0)
                SmsListContainer.Children.Add(ListRows.Divider());
            var value = displayList[i];
            SmsListContainer.Children.Add(
                ListRows.Single("sms", value, () => _viewModel?.RemoveSms(value))
            );
        }

        if (!_expanded && list.Count > CollapseThreshold)
        {
            SmsListContainer.Children.Add(ListRows.MoreLink(list.Count - CollapseThreshold, () =>
                {
                    _expanded = true;
                    RebuildList();
                }));
        }
    }

    private async void OnAddSmsClicked(object? sender, EventArgs e)
    {
        if (_parentPage == null || _viewModel == null)
            return;

        var sms = await DialogInputHelper.ShowSingleInput(
            _parentPage,
            "Add SMS",
            "Phone number",
            "Add",
            "sms_input",
            keyboard: Keyboard.Telephone
        );

        if (string.IsNullOrEmpty(sms))
            return;
        _viewModel.AddSms(sms);
    }

    private void OnInfoTapped(object? sender, EventArgs e) => InfoTapped?.Invoke(this, e);
}
