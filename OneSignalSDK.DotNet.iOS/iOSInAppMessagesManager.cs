using Com.OneSignal.iOS;
using Foundation;
using OneSignalSDK.DotNet.Core;
using OneSignalSDK.DotNet.Core.InAppMessages;
using OneSignalSDK.DotNet.iOS.Utilities;
using OneSignalNative = Com.OneSignal.iOS.OneSignal;

namespace OneSignalSDK.DotNet.iOS;

public class iOSInAppMessagesManager : Core.InAppMessages.IInAppMessagesManager
{
    public event EventHandler<InAppMessageWillDisplayEventArgs>? WillDisplay;
    public event EventHandler<InAppMessageDidDisplayEventArgs>? DidDisplay;
    public event EventHandler<InAppMessageWillDismissEventArgs>? WillDismiss;
    public event EventHandler<InAppMessageDidDismissEventArgs>? DidDismiss;
    public event EventHandler<InAppMessageClickedEventArgs>? Clicked;

    // Without the module, native falls back to a stub that logs a warning on every call.
    private static readonly Lazy<bool> ModuleIncluded = new(() =>
        ObjCRuntime.Class.GetHandle("OneSignalInAppMessages") != ObjCRuntime.NativeHandle.Zero
    );

    public bool Paused
    {
        // No in-app messages can show without the module, matching the native iOS stub.
        get => !IsModuleIncluded("getPaused") || OneSignalNative.InAppMessages.Paused;
        set
        {
            if (IsModuleIncluded("setPaused"))
                OneSignalNative.InAppMessages.SetPaused(value);
        }
    }

    private InternalInAppMessageLifeCycleListener? _lifecycleListener;

    private InternalInAppMessageClickListener? _clickListener;

    public void Initialize()
    {
        if (!ModuleIncluded.Value)
            return;
        _lifecycleListener = new InternalInAppMessageLifeCycleListener(this);
        _clickListener = new InternalInAppMessageClickListener(this);
        OneSignalNative.InAppMessages.AddLifecycleListener(_lifecycleListener);
        OneSignalNative.InAppMessages.AddClickListener(_clickListener);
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
        OneSignalNative.InAppMessages.AddTriggers(NativeConversion.DictToNSDict(triggers)!);
    }

    public void ClearTriggers()
    {
        if (IsModuleIncluded("clearTriggers"))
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
        Console.Error.WriteLine(
            $"OneSignal.InAppMessages.{method} was ignored because the in-app messages module is not included in this build."
        );
        return false;
    }

    private sealed class InternalInAppMessageClickListener
        : Com.OneSignal.iOS.OSInAppMessageClickListener
    {
        private iOSInAppMessagesManager _manager;

        public InternalInAppMessageClickListener(iOSInAppMessagesManager manager)
            : base()
        {
            _manager = manager;
        }

        public override void OnClickInAppMessage(
            Com.OneSignal.iOS.OSInAppMessageClickEvent clickEvent
        )
        {
            var args = new InAppMessageClickedEventArgs(
                FromNativeConversion.ToInAppMessage(clickEvent.Message),
                FromNativeConversion.ToInAppMessageClickResult(clickEvent.Result)
            );
            _manager.Clicked?.Invoke(this, args);
        }
    }

    private sealed class InternalInAppMessageLifeCycleListener
        : Com.OneSignal.iOS.OSInAppMessageLifecycleListener
    {
        private iOSInAppMessagesManager _manager;

        public InternalInAppMessageLifeCycleListener(iOSInAppMessagesManager manager)
            : base()
        {
            _manager = manager;
        }

        public override void OnWillDisplayInAppMessage(
            Com.OneSignal.iOS.OSInAppMessageWillDisplayEvent willDisplayEvent
        )
        {
            _manager.WillDisplay?.Invoke(_manager, GetWillDisplayArgs(willDisplayEvent));
        }

        public override void OnDidDisplayInAppMessage(
            Com.OneSignal.iOS.OSInAppMessageDidDisplayEvent didDisplayEvent
        )
        {
            _manager.DidDisplay?.Invoke(_manager, GetDidDisplayArgs(didDisplayEvent));
        }

        public override void OnWillDismissInAppMessage(
            Com.OneSignal.iOS.OSInAppMessageWillDismissEvent willDismissEvent
        )
        {
            _manager.WillDismiss?.Invoke(_manager, GetWillDismissArgs(willDismissEvent));
        }

        public override void OnDidDismissInAppMessage(
            Com.OneSignal.iOS.OSInAppMessageDidDismissEvent didDismissEvent
        )
        {
            _manager.DidDismiss?.Invoke(_manager, GetDidDismissArgs(didDismissEvent));
        }

        private InAppMessageWillDisplayEventArgs GetWillDisplayArgs(
            Com.OneSignal.iOS.OSInAppMessageWillDisplayEvent willDisplayEvent
        )
        {
            return new InAppMessageWillDisplayEventArgs(
                FromNativeConversion.ToInAppMessage(willDisplayEvent.Message)
            );
        }

        private InAppMessageDidDisplayEventArgs GetDidDisplayArgs(
            Com.OneSignal.iOS.OSInAppMessageDidDisplayEvent didDisplayEvent
        )
        {
            return new InAppMessageDidDisplayEventArgs(
                FromNativeConversion.ToInAppMessage(didDisplayEvent.Message)
            );
        }

        private InAppMessageWillDismissEventArgs GetWillDismissArgs(
            Com.OneSignal.iOS.OSInAppMessageWillDismissEvent willDismissEvent
        )
        {
            return new InAppMessageWillDismissEventArgs(
                FromNativeConversion.ToInAppMessage(willDismissEvent.Message)
            );
        }

        private InAppMessageDidDismissEventArgs GetDidDismissArgs(
            Com.OneSignal.iOS.OSInAppMessageDidDismissEvent didDismissEvent
        )
        {
            return new InAppMessageDidDismissEventArgs(
                FromNativeConversion.ToInAppMessage(didDismissEvent.Message)
            );
        }
    }
}
