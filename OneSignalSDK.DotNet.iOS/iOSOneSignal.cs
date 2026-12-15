using Foundation;
using OneSignalSDK.DotNet.Core;
using OneSignalSDK.DotNet.Core.Debug;
using OneSignalSDK.DotNet.Core.InAppMessages;
using OneSignalSDK.DotNet.Core.Internal.Utilities;
using OneSignalSDK.DotNet.Core.LiveActivities;
using OneSignalSDK.DotNet.Core.Location;
using OneSignalSDK.DotNet.Core.Notifications;
using OneSignalSDK.DotNet.Core.Session;
using OneSignalSDK.DotNet.Core.User;
using OneSignalSDK.DotNet.iOS.Utilities;
using OneSignalNative = Com.OneSignal.iOS.OneSignal;

namespace OneSignalSDK.DotNet.iOS;

public class iOSOneSignal : IOneSignal
{
    public IUserManager User { get; } = new iOSUserManager();

    public ISessionManager Session { get; } = new iOSSessionManager();

    public INotificationsManager Notifications { get; } = new iOSNotificationsManager();

    public ILocationManager Location { get; } = new iOSLocationManager();

    public IInAppMessagesManager InAppMessages { get; } = new iOSInAppMessagesManager();

    public IDebugManager Debug { get; } = new iOSDebugManager();

    public ILiveActivitiesManager LiveActivities { get; } = new iOSLiveActivitiesManager();

    public bool ConsentRequired
    {
        set => OneSignalNative.SetConsentRequired(value);
    }

    public bool ConsentGiven
    {
        set => OneSignalNative.SetConsentGiven(value);
    }

    public void Initialize(string appId)
    {
        // Native iOS declares appId non-optional, so the binding throws on null before any
        // native call. This guard is what turns that into the log-and-return the API promises.
        if (InputGuard.IsMissing(appId, "initialize: appId"))
            return;
        Com.OneSignal.iOS.OneSignalWrapper.SdkType = WrapperSDK.Type;

        var version = WrapperSDK.Version;
        if (version != null)
        {
            Com.OneSignal.iOS.OneSignalWrapper.SdkVersion = version;
        }

        OneSignalNative.Initialize(appId, new NSDictionary());

        ((iOSUserManager)User).RegisterJwtInvalidatedListener();
        ((iOSUserManager)User).Initialize();
        ((iOSNotificationsManager)Notifications).Initialize();
        ((iOSInAppMessagesManager)InAppMessages).Initialize();
    }

    public void Login(string externalId, string? jwtBearerToken = null)
    {
        // Same as Initialize: native iOS externalId is non-optional, so null must stop here.
        if (InputGuard.IsMissing(externalId, "login: externalId"))
            return;
        if (InputGuard.IsUnusableJwtArgument(jwtBearerToken))
        {
            OneSignalNative.Login(externalId);
            return;
        }
        OneSignalNative.Login(externalId, jwtBearerToken!);
        ((iOSUserManager)User).JwtAnswered(externalId);
    }

    public void UpdateUserJwt(string externalId, string token)
    {
        // Native declares both non-optional, so the binding would throw on null.
        if (
            InputGuard.IsInvalidJwtArgument(externalId, "updateUserJwt: externalId")
            || InputGuard.IsInvalidJwtArgument(token, "updateUserJwt: token")
        )
            return;
        OneSignalNative.UpdateUserJwt(externalId, token);
        ((iOSUserManager)User).JwtAnswered(externalId);
    }

    public void Logout()
    {
        OneSignalNative.Logout();
        ((iOSUserManager)User).ClearHeldJwtInvalidations();
    }
}
