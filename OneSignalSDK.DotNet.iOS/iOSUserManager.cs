using System.Reflection.Emit;
using Com.OneSignal.iOS;
using OneSignalSDK.DotNet.Core;
using OneSignalSDK.DotNet.Core.User;
using OneSignalSDK.DotNet.Core.User.Subscriptions;
using OneSignalSDK.DotNet.iOS.Utilities;
using static OneSignalSDK.DotNet.iOS.iOSPushSubscription;
using OneSignalNative = Com.OneSignal.iOS.OneSignal;

namespace OneSignalSDK.DotNet.iOS
{
    public class iOSUserManager : IUserManager
    {
        public string Language
        {
            set
            {
                // Empty string is the reset to the device language. Null is not.
                if (value == null)
                {
                    global::System.Diagnostics.Debug.WriteLine(
                        "OneSignal: setLanguage: language is required"
                    );
                    return;
                }
                OneSignalNative.User.SetLanguage(value);
            }
        }

        public IPushSubscription PushSubscription { get; } = new iOSPushSubscription();

        private InternalUserChangedHandler? _userChangedHandler;

        public void Initialize()
        {
            _userChangedHandler = new InternalUserChangedHandler(this);
            OneSignalNative.User.AddObserver(_userChangedHandler);
            ((iOSPushSubscription)PushSubscription).Initialize();
        }

        public string? OneSignalId => OneSignalNative.User.OnesignalId;

        public string? ExternalId => OneSignalNative.User.ExternalId;
        public event EventHandler<UserStateChangedEventArgs>? Changed;

        // One native listener per handler: native replays asks still pending (never answered by a
        // token, logout included) to each listener as it is added. Native holds listeners weakly,
        // so this list keeps them alive.
        private readonly List<(
            EventHandler<UserJwtInvalidatedEventArgs> Handler,
            InternalUserJwtInvalidatedListener Listener
        )> _jwtInvalidatedListeners =
            new List<(
                EventHandler<UserJwtInvalidatedEventArgs>,
                InternalUserJwtInvalidatedListener
            )>();

        public event EventHandler<UserJwtInvalidatedEventArgs> UserJwtInvalidated
        {
            add
            {
                if (value == null)
                    return;
                var listener = new InternalUserJwtInvalidatedListener(this, value);
                lock (_jwtInvalidatedListeners)
                {
                    _jwtInvalidatedListeners.Add((value, listener));
                }
                OneSignalNative.AddUserJwtInvalidatedListener(listener);
            }
            remove
            {
                if (value == null)
                    return;
                InternalUserJwtInvalidatedListener? listener = null;
                lock (_jwtInvalidatedListeners)
                {
                    var index = _jwtInvalidatedListeners.FindLastIndex(entry =>
                        entry.Handler == value
                    );
                    if (index < 0)
                        return;
                    listener = _jwtInvalidatedListeners[index].Listener;
                    _jwtInvalidatedListeners.RemoveAt(index);
                }
                // Native may already have queued a replay to this listener; it must not reach a
                // handler that was removed.
                listener.Removed = true;
                OneSignalNative.RemoveUserJwtInvalidatedListener(listener);
            }
        }

        public void AddAlias(string label, string id)
        {
            if (
                InputGuard.IsMissing(label, "addAlias: label")
                || InputGuard.IsMissing(id, "addAlias: id")
            )
                return;
            OneSignalNative.User.AddAliasWithLabel(label, id);
        }

        public void AddAliases(IDictionary<string, string> aliases)
        {
            if (InputGuard.HasMissingEntries(aliases, "addAliases", false))
                return;
            OneSignalNative.User.AddAliases(NativeConversion.DictToNSDict(aliases)!);
        }

        public void RemoveAlias(string label)
        {
            if (InputGuard.IsMissing(label, "removeAlias: label"))
                return;
            OneSignalNative.User.RemoveAlias(label);
        }

        public void RemoveAliases(params string[] labels)
        {
            if (InputGuard.IsMissingAny(labels, "removeAliases: label"))
                return;
            OneSignalNative.User.RemoveAliases(labels);
        }

        public void AddEmail(string email)
        {
            if (InputGuard.IsMissing(email, "addEmail: email"))
                return;
            OneSignalNative.User.AddEmail(email);
        }

        public void RemoveEmail(string email)
        {
            if (InputGuard.IsMissing(email, "removeEmail: email"))
                return;
            OneSignalNative.User.RemoveEmail(email);
        }

        public void AddSms(string sms)
        {
            if (InputGuard.IsMissing(sms, "addSms: sms"))
                return;
            OneSignalNative.User.AddSms(sms);
        }

        public void RemoveSms(string sms)
        {
            if (InputGuard.IsMissing(sms, "removeSms: sms"))
                return;
            OneSignalNative.User.RemoveSms(sms);
        }

        public void AddTag(string key, string value)
        {
            if (InputGuard.IsMissing(key, "addTag: key"))
                return;
            if (value == null)
            {
                System.Diagnostics.Debug.WriteLine("OneSignal: addTag: value is required");
                return;
            }
            OneSignalNative.User.AddTagWithKey(key, value);
        }

        public void AddTags(IDictionary<string, string> tags)
        {
            if (InputGuard.HasMissingEntries(tags, "addTags", true))
                return;
            OneSignalNative.User.AddTags(NativeConversion.DictToNSDict(tags)!);
        }

        public void RemoveTag(string key)
        {
            if (InputGuard.IsMissing(key, "removeTag: key"))
                return;
            OneSignalNative.User.RemoveTag(key);
        }

        public void RemoveTags(params string[] keys)
        {
            if (InputGuard.IsMissingAny(keys, "removeTags: key"))
                return;
            OneSignalNative.User.RemoveTags(keys);
        }

        public IDictionary<string, string>? GetTags() =>
            FromNativeConversion.NSDictToPureStringDict(OneSignalNative.User.GetTags());

        public void TrackEvent(string name, IDictionary<string, object>? properties = null)
        {
            if (InputGuard.IsMissing(name, "trackEvent: name"))
                return;
            OneSignalNative.User.TrackEventWithName(
                name,
                properties == null
                    ? null
                    : NativeConversion.DictToNSDict(InputGuard.ReplaceNonFiniteNumbers(properties))
            );
        }

        private sealed class InternalUserState : IUserState
        {
            public string? OneSignalId { get; }

            public string? ExternalId { get; }

            public InternalUserState(string? onesignalId, string? externalId)
            {
                OneSignalId = onesignalId;
                ExternalId = externalId;
            }
        }

        private sealed class InternalUserJwtInvalidatedListener
            : Com.OneSignal.iOS.OSUserJwtInvalidatedListener
        {
            private readonly iOSUserManager _manager;
            private readonly EventHandler<UserJwtInvalidatedEventArgs> _handler;

            public volatile bool Removed;

            public InternalUserJwtInvalidatedListener(
                iOSUserManager manager,
                EventHandler<UserJwtInvalidatedEventArgs> handler
            )
            {
                _manager = manager;
                _handler = handler;
            }

            public override void OnUserJwtInvalidatedWithEvent(OSUserJwtInvalidatedEvent e)
            {
                if (Removed || string.IsNullOrEmpty(e.ExternalId))
                    return;
                // A managed exception must not unwind into the native caller.
                try
                {
                    _handler(_manager, new UserJwtInvalidatedEventArgs(e.ExternalId));
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine(
                        "OneSignal: UserJwtInvalidated handler threw: " + ex.Message
                    );
                }
            }
        }

        private class InternalUserChangedHandler : Com.OneSignal.iOS.OSUserStateObserver
        {
            private iOSUserManager _manager;

            public InternalUserChangedHandler(iOSUserManager manager)
            {
                _manager = manager;
            }

            public override void OnUserStateDidChangeWithState(OSUserChangedState state)
            {
                var current = new InternalUserState(
                    state.Current.OnesignalId,
                    state.Current.ExternalId
                );
                var userChangedState = new UserChangedState(current);
                _manager.Changed?.Invoke(_manager, new UserStateChangedEventArgs(userChangedState));
            }
        }
    }

    public class iOSPushSubscription : IPushSubscription
    {
        public string? Token => OneSignalNative.User.PushSubscription.Token;

        public bool OptedIn => OneSignalNative.User.PushSubscription.OptedIn;

        public string? Id => OneSignalNative.User.PushSubscription.Id;

        public event EventHandler<PushSubscriptionChangedEventArgs>? Changed;

        private InternalPushSubscriptionChangedHandler? _pushSubscriptionChangedHandler;

        public void Initialize()
        {
            _pushSubscriptionChangedHandler = new InternalPushSubscriptionChangedHandler(this);
            OneSignalNative.User.PushSubscription.AddObserver(_pushSubscriptionChangedHandler);
        }

        public void OptIn()
        {
            OneSignalNative.User.PushSubscription.OptIn();
        }

        public void OptOut()
        {
            OneSignalNative.User.PushSubscription.OptOut();
        }

        private sealed class InternalPushSubscriptionState : IPushSubscriptionState
        {
            public string? Id { get; }

            public string? Token { get; }

            public bool OptedIn { get; }

            public InternalPushSubscriptionState(string? token, bool optedIn, string? id)
            {
                Token = token;
                OptedIn = optedIn;
                Id = id;
            }
        }

        private sealed class InternalPushSubscriptionChangedHandler
            : Com.OneSignal.iOS.OSPushSubscriptionObserver
        {
            private iOSPushSubscription _manager;

            public InternalPushSubscriptionChangedHandler(iOSPushSubscription manager)
            {
                _manager = manager;
            }

            public override void OnPushSubscriptionDidChangeWithState(
                OSPushSubscriptionChangedState state
            )
            {
                var previous = new InternalPushSubscriptionState(
                    state.Previous.Token,
                    state.Previous.OptedIn,
                    state.Previous.Id
                );
                var current = new InternalPushSubscriptionState(
                    state.Current.Token,
                    state.Current.OptedIn,
                    state.Current.Id
                );
                var changedState = new PushSubscriptionChangedState(previous, current);
                _manager.Changed?.Invoke(
                    _manager,
                    new PushSubscriptionChangedEventArgs(changedState)
                );
            }
        }
    }
}
