using OneSignalDemo.Controls;
using OneSignalDemo.ViewModels;

namespace OneSignalDemo.Controls.Sections;

public partial class EmailsSection : ContentView
{
    private AppViewModel? _viewModel;
    private Page? _parentPage;
    private bool _expanded;
    private const int CollapseThreshold = 5;

    public event EventHandler? InfoTapped;

    public EmailsSection()
    {
        InitializeComponent();
    }

    public void Initialize(AppViewModel viewModel, Page parentPage)
    {
        _viewModel = viewModel;
        _parentPage = parentPage;
        viewModel.EmailsList.CollectionChanged += (s, e) => RebuildList();
        viewModel.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(AppViewModel.IsLoading))
                RebuildList();
        };
        RebuildList();
    }

    private void RebuildList()
    {
        EmailListContainer.Children.Clear();
        var list = _viewModel?.EmailsList;

        if (list == null || list.Count == 0)
        {
            if (_viewModel?.IsLoading == true)
                EmailListContainer.Children.Add(new LoadingState("emails_loading"));
            else
                EmailListContainer.Children.Add(EmptyLabel);
            return;
        }

        var displayList =
            (!_expanded && list.Count > CollapseThreshold)
                ? list.Take(CollapseThreshold).ToList()
                : list.ToList();

        for (var i = 0; i < displayList.Count; i++)
        {
            if (i > 0)
                EmailListContainer.Children.Add(ListRows.Divider());
            var value = displayList[i];
            EmailListContainer.Children.Add(
                ListRows.Single("emails", value, () => _viewModel?.RemoveEmail(value))
            );
        }

        if (!_expanded && list.Count > CollapseThreshold)
        {
            EmailListContainer.Children.Add(ListRows.MoreLink(list.Count - CollapseThreshold, () =>
                {
                    _expanded = true;
                    RebuildList();
                }));
        }
    }

    private async void OnAddEmailClicked(object? sender, EventArgs e)
    {
        if (_parentPage == null || _viewModel == null)
            return;

        var email = await DialogInputHelper.ShowSingleInput(
            _parentPage,
            "Add Email",
            "Email address",
            "Add",
            "email_input"
        );

        if (string.IsNullOrEmpty(email))
            return;
        _viewModel.AddEmail(email);
    }

    private void OnInfoTapped(object? sender, EventArgs e) => InfoTapped?.Invoke(this, e);
}
