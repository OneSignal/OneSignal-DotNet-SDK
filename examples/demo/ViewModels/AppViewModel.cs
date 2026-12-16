using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OneSignalDemo.Models;
using OneSignalDemo.Services;
using OneSignalSDK.DotNet;
using OneSignalSDK.DotNet.Core.User;
using OneSignalSDK.DotNet.Core.User.Subscriptions;

namespace OneSignalDemo.ViewModels;

public partial class AppViewModel : ObservableObject
{
    private readonly PreferencesService _prefs;
    private readonly OneSignalApiService _apiService;

    // App section
    [ObservableProperty]
    private string _appId = "";

    [ObservableProperty]
    private bool _consentRequired;

    [ObservableProperty]
    private bool _privacyConsentGiven;

    [ObservableProperty]
    private string _externalIdDisplay = "—";

    [ObservableProperty]
    private bool _isLoggedIn;

    [ObservableProperty]
    private string _loginButtonText = "Login User";

    [ObservableProperty]
    private string _oneSignalId = "—";

    [ObservableProperty]
    private string _language = "";

    // Push section
    [ObservableProperty]
    private string _pushSubscriptionId = "—";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PushSubscriptionStatus))]
    private bool _isPushEnabled;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PushSubscriptionStatus))]
    private bool _hasNotificationPermission;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PushSubscriptionStatus))]
    private string? _pushToken;

    public string PushSubscriptionStatus =>
        IsPushEnabled && HasNotificationPermission && !string.IsNullOrEmpty(PushToken)
            ? "Subscribed"
            : "Unsubscribed";

    // IAM section
    [ObservableProperty]
    private bool _inAppMessagesPaused;

    // Location section
    [ObservableProperty]
    private bool _locationShared;

    // Live Activities section
    [ObservableProperty]
    private string _liveActivityId = "order-1";

    [ObservableProperty]
    private string _liveActivityOrderNumber = "ORD-1234";

    [ObservableProperty]
    private int _liveActivityStatusIndex;

    [ObservableProperty]
    private string _liveActivityUpdateButtonText = "Update → On The Way";

    [ObservableProperty]
    private bool _isLiveActivityUpdating;

    private static readonly (string Status, string Message, string EstimatedTime)[] OrderStatuses =
    {
        ("preparing", "Your order is being prepared", "15 min"),
        ("on_the_way", "Driver is heading your way", "10 min"),
        ("delivered", "Order delivered!", ""),
    };

    // Loading
    [ObservableProperty]
    private bool _isLoading;

    // Drops stale fetchUserDataFromApi responses (mirrors requestSequenceRef in RN useOneSignal).
    private int _requestSequence;

    // Lists
    public ObservableCollection<KeyValuePair<string, string>> AliasesList { get; } = new();
    public ObservableCollection<string> EmailsList { get; } = new();
    public ObservableCollection<string> SmsNumbersList { get; } = new();
    public ObservableCollection<KeyValuePair<string, string>> TagsList { get; } = new();
    public ObservableCollection<KeyValuePair<string, string>> TriggersList { get; } = new();

    public AppViewModel(PreferencesService prefs, OneSignalApiService apiService)
    {
        _prefs = prefs;
        _apiService = apiService;

        OneSignal.User.PushSubscription.Changed += OnPushSubscriptionChanged;
        OneSignal.Notifications.PermissionChanged += OnPermissionChanged;
        OneSignal.User.Changed += OnUserChanged;
        OneSignal.User.UserJwtInvalidated += OnUserJwtInvalidated;
    }

    private static string FormatPushId(string? value, bool hasNotificationPermission) =>
        hasNotificationPermission && !string.IsNullOrEmpty(value) ? value : "—";

    private static string FormatId(string? value) => string.IsNullOrEmpty(value) ? "—" : value;

    private static string NullIfEmpty(string? value) =>
        string.IsNullOrEmpty(value) ? "null" : value;

    private static string FormatBool(bool value) => value ? "true" : "false";

    private static string FormatToken(string? value) =>
        string.IsNullOrEmpty(value) ? "null" : $"{value[..Math.Min(8, value.Length)]}…";

    public async Task LoadInitialStateAsync()
    {
        AppId = _apiService.GetAppId();
        ConsentRequired = _prefs.ConsentRequired;
        PrivacyConsentGiven = _prefs.PrivacyConsent;
        InAppMessagesPaused = OneSignal.InAppMessages.Paused;
        LocationShared = OneSignal.Location.IsShared;
        HasNotificationPermission = OneSignal.Notifications.Permission;
        Language = _prefs.Language;

        var extId = OneSignal.User.ExternalId ?? _prefs.ExternalUserId;
        UpdateUserStatus(extId);

        PushSubscriptionId = FormatPushId(
            OneSignal.User.PushSubscription.Id,
            HasNotificationPermission
        );
        IsPushEnabled = OneSignal.User.PushSubscription.OptedIn;
        PushToken = OneSignal.User.PushSubscription.Token;

        var onesignalId = OneSignal.User.OneSignalId;
        OneSignalId = FormatId(onesignalId);
        if (!string.IsNullOrEmpty(onesignalId))
        {
            await FetchUserDataFromApiAsync();
        }
    }

    public async Task PromptPushAsync()
    {
        if (!HasNotificationPermission)
        {
            var granted = await OneSignal.Notifications.RequestPermissionAsync(false);
            HasNotificationPermission = granted;
        }
    }

    private void UpdateUserStatus(string? externalId)
    {
        var loggedIn = !string.IsNullOrEmpty(externalId);
        LoginButtonText = loggedIn ? "Switch User" : "Login User";
        ExternalIdDisplay = loggedIn ? externalId! : "—";
        IsLoggedIn = loggedIn;
    }

    // Login
    public async Task LoginUserAsync(string externalUserId, string? jwt = null)
    {
        if (string.IsNullOrWhiteSpace(externalUserId))
            return;
        if (externalUserId == _prefs.ExternalUserId)
        {
            // Same user: native emits no user change and keeps its token when none is passed.
            if (jwt != null)
                _prefs.JwtToken = jwt;
            OneSignal.Login(externalUserId, jwt);
            ResetLanguagePicker();
            LogService.Info($"Login: {externalUserId}");
            await FetchUserDataFromApiAsync();
            return;
        }

        IsLoading = true;
        // Drops any fetch still in flight for the previous user.
        _requestSequence++;
        ClearUserData();
        // The user-state change can arrive right after Login, and its fetch reads these back.
        _prefs.ExternalUserId = externalUserId;
        _prefs.JwtToken = jwt;
        OneSignal.Login(externalUserId, jwt);
        ResetLanguagePicker();
        UpdateUserStatus(externalUserId);
        LogService.Info($"Login: {externalUserId}");
        // The signed lookup needs no OneSignal ID, so a returning user loads now. iOS sends no
        // user-state change when switching back to the last user it reported.
        if (!string.IsNullOrWhiteSpace(jwt))
            await FetchUserDataFromApiAsync();
        // Otherwise the user-state change runs FetchUserDataFromApiAsync once the new OneSignal
        // ID is assigned, and that fetch clears IsLoading.
    }

    [RelayCommand]
    public async Task LogoutUserAsync()
    {
        IsLoading = true;
        _requestSequence++;
        OneSignal.Logout();
        _prefs.ExternalUserId = null;
        _prefs.JwtToken = null;
        ClearUserData();
        UpdateUserStatus(null);
        ResetLanguagePicker();
        IsLoading = false;
        LogService.Info("Logged out");
    }

    public async Task UpdateUserJwtAsync(string externalUserId, string token)
    {
        if (string.IsNullOrWhiteSpace(externalUserId) || string.IsNullOrWhiteSpace(token))
            return;
        OneSignal.UpdateUserJwt(externalUserId, token);
        LogService.Info($"Update User JWT: {externalUserId}");
        if (externalUserId != (OneSignal.User.ExternalId ?? _prefs.ExternalUserId))
            return;
        _prefs.JwtToken = token;
        await FetchUserDataFromApiAsync();
    }

    // Clears only the cached choice. SetLanguage("") would send the device
    // language and overwrite the user's backend value.
    private void ResetLanguagePicker()
    {
        _prefs.Language = "";
        Language = "";
    }

    // Empty string resets the SDK to the device language.
    public void SetLanguage(string language)
    {
        OneSignal.User.Language = language;
        _prefs.Language = language;
        Language = language;
        LogService.Info(
            $"Language set to: {(string.IsNullOrEmpty(language) ? "device default" : language)}"
        );
    }

    private void ClearUserData()
    {
        AliasesList.Clear();
        EmailsList.Clear();
        SmsNumbersList.Clear();
        TriggersList.Clear();
        TagsList.Clear();
    }

    // Aliases
    [RelayCommand]
    public void AddAlias(KeyValuePair<string, string> pair)
    {
        OneSignal.User.AddAlias(pair.Key, pair.Value);
        UpsertAlias(pair.Key, pair.Value);
        LogService.Info($"Alias added: {pair.Key}");
    }

    [RelayCommand]
    public void AddAliases(IDictionary<string, string> aliases)
    {
        OneSignal.User.AddAliases(aliases);
        foreach (var kv in aliases)
            UpsertAlias(kv.Key, kv.Value);
        LogService.Info($"{aliases.Count} alias(es) added");
    }

    private void UpsertAlias(string key, string value)
    {
        var existing = AliasesList.FirstOrDefault(a => a.Key == key);
        if (existing.Key != null)
        {
            var idx = AliasesList.IndexOf(existing);
            AliasesList[idx] = new KeyValuePair<string, string>(key, value);
        }
        else
        {
            AliasesList.Add(new KeyValuePair<string, string>(key, value));
        }
    }

    // Emails
    [RelayCommand]
    public void AddEmail(string email)
    {
        OneSignal.User.AddEmail(email);
        if (!EmailsList.Contains(email))
            EmailsList.Add(email);
        LogService.Info($"Email added: {email}");
    }

    [RelayCommand]
    public void RemoveEmail(string email)
    {
        OneSignal.User.RemoveEmail(email);
        EmailsList.Remove(email);
        LogService.Info($"Email removed: {email}");
    }

    // SMS
    [RelayCommand]
    public void AddSms(string sms)
    {
        OneSignal.User.AddSms(sms);
        if (!SmsNumbersList.Contains(sms))
            SmsNumbersList.Add(sms);
        LogService.Info($"SMS added: {sms}");
    }

    [RelayCommand]
    public void RemoveSms(string sms)
    {
        OneSignal.User.RemoveSms(sms);
        SmsNumbersList.Remove(sms);
        LogService.Info($"SMS removed: {sms}");
    }

    // Tags
    [RelayCommand]
    public void AddTag(KeyValuePair<string, string> pair)
    {
        OneSignal.User.AddTag(pair.Key, pair.Value);
        UpsertTag(pair.Key, pair.Value);
        LogService.Info($"Tag added: {pair.Key}");
    }

    [RelayCommand]
    public void AddTags(IDictionary<string, string> tags)
    {
        OneSignal.User.AddTags(tags);
        foreach (var kv in tags)
            UpsertTag(kv.Key, kv.Value);
        LogService.Info($"{tags.Count} tag(s) added");
    }

    [RelayCommand]
    public void RemoveTag(string key)
    {
        OneSignal.User.RemoveTag(key);
        var item = TagsList.FirstOrDefault(t => t.Key == key);
        if (item.Key != null)
            TagsList.Remove(item);
        LogService.Info($"Tag removed: {key}");
    }

    [RelayCommand]
    public void RemoveSelectedTags(IEnumerable<string> keys)
    {
        var keyList = keys.ToList();
        OneSignal.User.RemoveTags(keyList.ToArray());
        foreach (var key in keyList)
        {
            var item = TagsList.FirstOrDefault(t => t.Key == key);
            if (item.Key != null)
                TagsList.Remove(item);
        }
        LogService.Info($"{keyList.Count} tag(s) removed");
    }

    private void UpsertTag(string key, string value)
    {
        var existing = TagsList.FirstOrDefault(t => t.Key == key);
        if (existing.Key != null)
        {
            var idx = TagsList.IndexOf(existing);
            TagsList[idx] = new KeyValuePair<string, string>(key, value);
        }
        else
        {
            TagsList.Add(new KeyValuePair<string, string>(key, value));
        }
    }

    // Triggers
    [RelayCommand]
    public void AddTrigger(KeyValuePair<string, string> pair)
    {
        OneSignal.InAppMessages.AddTrigger(pair.Key, pair.Value);
        UpsertTrigger(pair.Key, pair.Value);
        LogService.Info($"Trigger added: {pair.Key}");
    }

    [RelayCommand]
    public void AddTriggers(IDictionary<string, string> triggers)
    {
        OneSignal.InAppMessages.AddTriggers(triggers);
        foreach (var kv in triggers)
            UpsertTrigger(kv.Key, kv.Value);
        LogService.Info($"{triggers.Count} trigger(s) added");
    }

    [RelayCommand]
    public void RemoveTrigger(string key)
    {
        OneSignal.InAppMessages.RemoveTrigger(key);
        var item = TriggersList.FirstOrDefault(t => t.Key == key);
        if (item.Key != null)
            TriggersList.Remove(item);
        LogService.Info($"Trigger removed: {key}");
    }

    [RelayCommand]
    public void RemoveSelectedTriggers(IEnumerable<string> keys)
    {
        var keyList = keys.ToList();
        OneSignal.InAppMessages.RemoveTriggers(keyList.ToArray());
        foreach (var key in keyList)
        {
            var item = TriggersList.FirstOrDefault(t => t.Key == key);
            if (item.Key != null)
                TriggersList.Remove(item);
        }
        LogService.Info($"{keyList.Count} trigger(s) removed");
    }

    [RelayCommand]
    public void ClearTriggers()
    {
        OneSignal.InAppMessages.ClearTriggers();
        TriggersList.Clear();
        LogService.Info("All triggers cleared");
    }

    public void UpsertTrigger(string key, string value)
    {
        var existing = TriggersList.FirstOrDefault(t => t.Key == key);
        if (existing.Key != null)
        {
            var idx = TriggersList.IndexOf(existing);
            TriggersList[idx] = new KeyValuePair<string, string>(key, value);
        }
        else
        {
            TriggersList.Add(new KeyValuePair<string, string>(key, value));
        }
    }

    // Outcomes
    [RelayCommand]
    public void SendOutcome(string name)
    {
        OneSignal.Session.AddOutcome(name);
        LogService.Info($"Outcome sent: {name}");
    }

    [RelayCommand]
    public void SendUniqueOutcome(string name)
    {
        OneSignal.Session.AddUniqueOutcome(name);
        LogService.Info($"Unique outcome sent: {name}");
    }

    public void SendOutcomeWithValue(string name, float value)
    {
        OneSignal.Session.AddOutcomeWithValue(name, value);
        LogService.Info($"Outcome with value sent: {name} = {value}");
    }

    // Track Event
    public void TrackEvent(string name, IDictionary<string, object>? properties = null)
    {
        OneSignal.User.TrackEvent(name, properties);
        LogService.Info($"Event tracked: {name}");
    }

    // Notifications
    [RelayCommand]
    public async Task SendNotificationAsync(NotificationType type)
    {
        var pushId = OneSignal.User.PushSubscription.Id;
        if (string.IsNullOrEmpty(pushId))
        {
            LogService.Info("Failed to send notification");
            return;
        }
        var success = await _apiService.SendNotificationAsync(type, pushId);
        LogService.Info(success ? $"Notification sent: {type}" : "Failed to send notification");
    }

    [RelayCommand]
    public void ClearAllNotifications()
    {
        OneSignal.Notifications.ClearAllNotifications();
        LogService.Info("All notifications cleared");
    }

    public async Task SendCustomNotificationAsync(string title, string body)
    {
        var pushId = OneSignal.User.PushSubscription.Id;
        if (string.IsNullOrEmpty(pushId))
        {
            LogService.Info("Failed to send notification");
            return;
        }
        var success = await _apiService.SendCustomNotificationAsync(title, body, pushId);
        LogService.Info(success ? $"Notification sent: {title}" : "Failed to send notification");
    }

    // IAM
    public void SetIamPaused(bool paused)
    {
        OneSignal.InAppMessages.Paused = paused;
        _prefs.IamPaused = paused;
        InAppMessagesPaused = paused;
        LogService.Info(paused ? "In-App Messages paused" : "In-App Messages resumed");
    }

    public void SendInAppMessage(InAppMessageType type)
    {
        var triggerValue = type.GetTriggerValue();
        OneSignal.InAppMessages.AddTrigger("iam_type", triggerValue);
        UpsertTrigger("iam_type", triggerValue);
        LogService.Info($"Sent In-App Message: {type.GetDisplayName()}");
    }

    // Location
    public void SetLocationSharedValue(bool shared)
    {
        OneSignal.Location.IsShared = shared;
        _prefs.LocationShared = shared;
        LocationShared = shared;
        LogService.Info(shared ? "Location sharing enabled" : "Location sharing disabled");
    }

    [RelayCommand]
    public void PromptLocation()
    {
        OneSignal.Location.RequestPermission();
        LogService.Info("Location permission requested");
    }

    // Live Activities
    public bool HasApiKey() => _apiService.HasApiKey();

    public void StartLiveActivity()
    {
        var activityId = LiveActivityId;
        if (string.IsNullOrWhiteSpace(activityId))
            return;

        var currentStatus = OrderStatuses[0];
        var attributes = new Dictionary<string, object>
        {
            ["orderNumber"] = LiveActivityOrderNumber,
        };
        var content = new Dictionary<string, object>
        {
            ["status"] = currentStatus.Status,
            ["message"] = currentStatus.Message,
            ["estimatedTime"] = currentStatus.EstimatedTime,
        };

        OneSignal.LiveActivities.StartDefault(activityId, attributes, content);
        LiveActivityStatusIndex = 0;
        UpdateLiveActivityButtonText();
        LogService.Info($"Started Live Activity: {activityId}");
    }

    public async Task UpdateLiveActivityAsync()
    {
        var activityId = LiveActivityId;
        if (string.IsNullOrWhiteSpace(activityId) || IsLiveActivityUpdating)
            return;

        IsLiveActivityUpdating = true;

        var nextIndex = LiveActivityStatusIndex + 1;
        if (nextIndex >= OrderStatuses.Length)
            nextIndex = 0;

        var nextStatus = OrderStatuses[nextIndex];
        var eventUpdates = new Dictionary<string, object>
        {
            ["status"] = nextStatus.Status,
            ["message"] = nextStatus.Message,
            ["estimatedTime"] = nextStatus.EstimatedTime,
        };

        var success = await _apiService.UpdateLiveActivityAsync(activityId, "update", eventUpdates);

        if (success)
        {
            LiveActivityStatusIndex = nextIndex;
            UpdateLiveActivityButtonText();
            LogService.Info($"Updated Live Activity: {activityId}");
        }
        else
        {
            LogService.Info("Failed to update Live Activity");
        }

        IsLiveActivityUpdating = false;
    }

    public async Task EndLiveActivityAsync()
    {
        var activityId = LiveActivityId;
        if (string.IsNullOrWhiteSpace(activityId) || IsLiveActivityUpdating)
            return;

        IsLiveActivityUpdating = true;

        var eventUpdates = new Dictionary<string, object> { ["message"] = "Ended" };

        var success = await _apiService.UpdateLiveActivityAsync(activityId, "end", eventUpdates);

        if (success)
        {
            LiveActivityStatusIndex = 0;
            UpdateLiveActivityButtonText();
            LogService.Info($"Ended Live Activity: {activityId}");
        }
        else
        {
            LogService.Info("Failed to end Live Activity");
        }

        IsLiveActivityUpdating = false;
    }

    private void UpdateLiveActivityButtonText()
    {
        var nextIndex = LiveActivityStatusIndex + 1;
        if (nextIndex >= OrderStatuses.Length)
            nextIndex = 0;

        var nextStatus = System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(
            OrderStatuses[nextIndex].Status.Replace('_', ' ')
        );
        LiveActivityUpdateButtonText = $"Update → {nextStatus}";
    }

    // Consent
    public void SetConsentRequired(bool required)
    {
        OneSignal.ConsentRequired = required;
        _prefs.ConsentRequired = required;
        ConsentRequired = required;
    }

    public void SetConsentGiven(bool granted)
    {
        OneSignal.ConsentGiven = granted;
        _prefs.PrivacyConsent = granted;
        PrivacyConsentGiven = granted;
    }

    // Toggle push
    public void SetPushEnabled(bool enabled)
    {
        if (enabled)
            OneSignal.User.PushSubscription.OptIn();
        else
            OneSignal.User.PushSubscription.OptOut();
        IsPushEnabled = enabled;
        LogService.Info(enabled ? "Push enabled" : "Push disabled");
    }

    // Observers
    private void OnPushSubscriptionChanged(object? sender, PushSubscriptionChangedEventArgs args)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            var previous = args.State.Previous;
            var current = args.State.Current;
            PushSubscriptionId = FormatPushId(current.Id, HasNotificationPermission);
            IsPushEnabled = current.OptedIn;
            PushToken = current.Token;
            LogService.Show(
                $"Push subscription changed: id={NullIfEmpty(previous.Id)} → {NullIfEmpty(current.Id)}, optedIn={FormatBool(previous.OptedIn)} → {FormatBool(current.OptedIn)}, token={FormatToken(previous.Token)} → {FormatToken(current.Token)}"
            );
        });
    }

    private void OnPermissionChanged(
        object? sender,
        OneSignalSDK.DotNet.Core.Notifications.NotificationPermissionChangedEventArgs args
    )
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            HasNotificationPermission = args.Permission;
            PushSubscriptionId = FormatPushId(
                OneSignal.User.PushSubscription.Id,
                HasNotificationPermission
            );
            LogService.Show($"Permission changed: {FormatBool(args.Permission)}");
        });
    }

    // Only logs: the tester recovers with Update User JWT.
    private void OnUserJwtInvalidated(object? sender, UserJwtInvalidatedEventArgs args)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            LogService.Show($"JWT invalidated: {args.ExternalId}");
            if (args.ExternalId == _prefs.ExternalUserId)
            {
                _prefs.JwtToken = null;
                // A login waiting on this user's token gets no user-state change until a new
                // one is supplied.
                IsLoading = false;
            }
        });
    }

    private void OnUserChanged(
        object? sender,
        OneSignalSDK.DotNet.Core.User.UserStateChangedEventArgs args
    )
    {
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            var nextOneSignalId = string.IsNullOrEmpty(args.State.Current.OneSignalId)
                ? null
                : args.State.Current.OneSignalId;
            var nextExternalId = string.IsNullOrEmpty(args.State.Current.ExternalId)
                ? null
                : args.State.Current.ExternalId;

            LogService.Show(
                $"User changed: onesignalId={nextOneSignalId ?? "null"}, externalId={nextExternalId ?? "null"}"
            );

            OneSignalId = FormatId(nextOneSignalId);
            UpdateUserStatus(nextExternalId ?? _prefs.ExternalUserId);

            // Skip the API fetch until the backend has assigned a OneSignal ID;
            // /users/by/onesignal_id/ would 404 otherwise.
            if (nextOneSignalId == null)
            {
                IsLoading = false;
                return;
            }

            await FetchUserDataFromApiAsync();
        });
    }

    public async Task FetchUserDataFromApiAsync()
    {
        var requestId = ++_requestSequence;
        IsLoading = true;

        try
        {
            // Identity-verified apps reject unauthenticated lookups, and a logged-in user there
            // always has a JWT, so a cached token selects the signed external_id lookup.
            var externalId = _prefs.ExternalUserId;
            var jwt = string.IsNullOrEmpty(externalId) ? null : _prefs.JwtToken;
            var onesignalId = OneSignal.User.OneSignalId;
            if (jwt == null && string.IsNullOrEmpty(onesignalId))
                return;

            var userData =
                jwt != null
                    ? await _apiService.FetchUserByExternalIdAsync(externalId!, jwt)
                    : await _apiService.FetchUserAsync(onesignalId!);
            if (userData == null)
                return;

            // Drop the response if a newer fetch has started, or the user changed, while we were
            // awaiting.
            if (_requestSequence != requestId || _prefs.ExternalUserId != externalId)
                return;

            // Merge, not replace: writes held while the JWT was invalid can still be queued when
            // this GET returns, and replacing would drop them from the lists until the next login.
            MergePairs(AliasesList, userData.Aliases);
            MergePairs(TagsList, userData.Tags);
            MergeUnique(EmailsList, userData.Emails);
            MergeUnique(SmsNumbersList, userData.SmsNumbers);

            if (userData.ExternalId != null)
                UpdateUserStatus(userData.ExternalId);
        }
        catch (Exception e)
        {
            LogService.Error($"Error fetching user data: {e.Message}");
        }
        finally
        {
            if (_requestSequence == requestId)
                IsLoading = false;
        }
    }

    private static void MergePairs(
        ObservableCollection<KeyValuePair<string, string>> target,
        IDictionary<string, string> source
    )
    {
        foreach (var kv in source)
        {
            var existing = target.FirstOrDefault(p => p.Key == kv.Key);
            if (existing.Key != null)
            {
                var idx = target.IndexOf(existing);
                if (!string.Equals(existing.Value, kv.Value, StringComparison.Ordinal))
                    target[idx] = new KeyValuePair<string, string>(kv.Key, kv.Value);
            }
            else
            {
                target.Add(new KeyValuePair<string, string>(kv.Key, kv.Value));
            }
        }
    }

    private static void MergeUnique(ObservableCollection<string> target, IEnumerable<string> source)
    {
        foreach (var item in source)
        {
            if (!target.Contains(item))
                target.Add(item);
        }
    }
}
