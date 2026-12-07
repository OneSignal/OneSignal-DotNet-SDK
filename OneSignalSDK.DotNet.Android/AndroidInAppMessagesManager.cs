using Com.OneSignal.Android.InAppMessages;
using OneSignalSDK.DotNet.Android.Utilities;
using OneSignalSDK.DotNet.Core;
using OneSignalSDK.DotNet.Core.InAppMessages;
using OneSignalNative = Com.OneSignal.Android.OneSignal;

namespace OneSignalSDK.DotNet.Android;

public class AndroidInAppMessagesManager
    : OneSignalSDK.DotNet.Core.InAppMessages.IInAppMessagesManager
{
    public event EventHandler<InAppMessageWillDisplayEventArgs>? WillDisplay;
    public event EventHandler<InAppMessageDidDisplayEventArgs>? DidDisplay;
    public event EventHandler<InAppMessageWillDismissEventArgs>? WillDismiss;
    public event EventHandler<InAppMessageDidDismissEventArgs>? DidDismiss;
    public event EventHandler<InAppMessageClickedEventArgs>? Clicked;

    // Without the module, native falls back to a stub that throws on every call.
    // Core keeps this class through R8, and the SDK loads it to detect the module.
    // PublicationOnly retries instead of caching an exception, such as a read before the app context exists.
    private static readonly Lazy<bool> ModuleIncluded = new(
        () =>
        {
            try
            {
                Java.Lang.Class.ForName(
                    "com.onesignal.inAppMessages.InAppMessagesModule",
                    false,
                    global::Android.App.Application.Context.ClassLoader
                );
                return true;
            }
            catch (Java.Lang.ClassNotFoundException)
            {
                return false;
            }
        },
        LazyThreadSafetyMode.PublicationOnly
    );

    public bool Paused
    {
        // No in-app messages can show without the module, matching the native iOS stub.
        get => !ModuleIncluded.Value || OneSignalNative.InAppMessages.Paused;
        set
        {
            if (IsModuleIncluded("setPaused"))
                OneSignalNative.InAppMessages.Paused = value;
        }
    }

    private InternalInAppMessageEventsHandler? _inAppMessageEventsHandler;

    public void Initialize()
    {
        if (!ModuleIncluded.Value)
            return;
        _inAppMessageEventsHandler = new InternalInAppMessageEventsHandler(this);
        OneSignalNative.InAppMessages.AddClickListener(_inAppMessageEventsHandler);
        OneSignalNative.InAppMessages.AddLifecycleListener(_inAppMessageEventsHandler);
    }

    public void AddTrigger(string key, string value)
    {
        if (!IsModuleIncluded("addTrigger"))
            return;
        if (InputGuard.IsMissing(key, "addTrigger: key"))
            return;
        if (value == null)
        {
            System.Diagnostics.Debug.WriteLine("OneSignal: addTrigger: value is required");
            return;
        }
        OneSignalNative.InAppMessages.AddTrigger(key, value);
    }

    public void AddTriggers(IDictionary<string, string> triggers)
    {
        if (!IsModuleIncluded("addTriggers"))
            return;
        if (InputGuard.HasMissingEntries(triggers, "addTriggers", true))
            return;
        IDictionary<string, string> jTriggers = new Dictionary<string, string>();
        foreach (var trigger in triggers)
        {
            jTriggers[trigger.Key] = trigger.Value;
        }

        OneSignalNative.InAppMessages.AddTriggers(jTriggers);
    }

    public void ClearTriggers()
    {
        if (!IsModuleIncluded("clearTriggers"))
            return;
        OneSignalNative.InAppMessages.ClearTriggers();
    }

    public void RemoveTrigger(string key)
    {
        if (!IsModuleIncluded("removeTrigger"))
            return;
        if (InputGuard.IsMissing(key, "removeTrigger: key"))
            return;
        OneSignalNative.InAppMessages.RemoveTrigger(key);
    }

    public void RemoveTriggers(params string[] keys)
    {
        if (!IsModuleIncluded("removeTriggers"))
            return;
        if (InputGuard.IsMissingAny(keys, "removeTriggers: key"))
            return;
        OneSignalNative.InAppMessages.RemoveTriggers(keys);
    }

    private static bool IsModuleIncluded(string method)
    {
        if (ModuleIncluded.Value)
            return true;
        global::Android.Util.Log.Warn(
            "OneSignal",
            $"OneSignal.InAppMessages.{method} was ignored because the in-app messages module is not included in this build."
        );
        return false;
    }

    private class InternalInAppMessageEventsHandler
        : Java.Lang.Object,
            Com.OneSignal.Android.InAppMessages.IInAppMessageClickListener,
            Com.OneSignal.Android.InAppMessages.IInAppMessageLifecycleListener
    {
        private AndroidInAppMessagesManager _manager;

        public InternalInAppMessageEventsHandler(AndroidInAppMessagesManager manager)
        {
            _manager = manager;
        }

        public void OnClick(IInAppMessageClickEvent clickEvent)
        {
            var args = new InAppMessageClickedEventArgs(
                FromNativeConversion.ToInAppMessage(clickEvent.Message),
                FromNativeConversion.ToInAppMessageClickResult(clickEvent.Result)
            );
            _manager.Clicked?.Invoke(_manager, args);
        }

        public void OnWillDisplay(IInAppMessageWillDisplayEvent willDisplayEvent)
        {
            _manager.WillDisplay?.Invoke(_manager, GetWillDisplayEventArgs(willDisplayEvent));
        }

        public void OnDidDisplay(IInAppMessageDidDisplayEvent didDisplayEvent)
        {
            _manager.DidDisplay?.Invoke(_manager, GetDidDisplayEventArgs(didDisplayEvent));
        }

        public void OnWillDismiss(IInAppMessageWillDismissEvent willDismissEvent)
        {
            _manager.WillDismiss?.Invoke(_manager, GetWillDismissEventArgs(willDismissEvent));
        }

        public void OnDidDismiss(IInAppMessageDidDismissEvent didDismissEvent)
        {
            _manager.DidDismiss?.Invoke(_manager, GetDidDismissEventArgs(didDismissEvent));
        }

        private InAppMessageWillDisplayEventArgs GetWillDisplayEventArgs(
            Com.OneSignal.Android.InAppMessages.IInAppMessageWillDisplayEvent willDisplayEvent
        )
        {
            return new InAppMessageWillDisplayEventArgs(
                FromNativeConversion.ToInAppMessage(willDisplayEvent.Message)
            );
        }

        private InAppMessageDidDisplayEventArgs GetDidDisplayEventArgs(
            Com.OneSignal.Android.InAppMessages.IInAppMessageDidDisplayEvent didDisplayEvent
        )
        {
            return new InAppMessageDidDisplayEventArgs(
                FromNativeConversion.ToInAppMessage(didDisplayEvent.Message)
            );
        }

        private InAppMessageWillDismissEventArgs GetWillDismissEventArgs(
            Com.OneSignal.Android.InAppMessages.IInAppMessageWillDismissEvent willDismissEvent
        )
        {
            return new InAppMessageWillDismissEventArgs(
                FromNativeConversion.ToInAppMessage(willDismissEvent.Message)
            );
        }

        private InAppMessageDidDismissEventArgs GetDidDismissEventArgs(
            Com.OneSignal.Android.InAppMessages.IInAppMessageDidDismissEvent didDismissEvent
        )
        {
            return new InAppMessageDidDismissEventArgs(
                FromNativeConversion.ToInAppMessage(didDismissEvent.Message)
            );
        }
    }
}
