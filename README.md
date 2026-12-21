<p align="center">
  <a href="https://onesignal.com"><img src="https://raw.githubusercontent.com/OneSignal/sdk-shared/main/assets/onesignal_logo_icon.png" alt="OneSignal" width="80"></a>
</p>

<h1 align="center">OneSignal .NET SDK</h1>

<p align="center">OneSignal is a customer engagement platform for email, push, SMS, and in-app messages.</p>

<p align="center">This package adds the OneSignal SDK to your .NET app, including support for Live Activities.</p>

#### Installation and Setup

.NET6+ projects: See the [Setup Documentation](https://documentation.onesignal.com/docs/net-sdk-setup) for installation and setup instructions.
Xamarin projects: See the [Setup Documentation](https://documentation.onesignal.com/docs/xamarin-sdk-setup) for installation and setup instructions.

#### API

See OneSignal's [.NET SDK API](https://documentation.onesignal.com/docs/net-client-sdk) page for a list of all available methods.

#### Disable Location Module

By default, `OneSignalSDK.DotNet` includes OneSignal's native location module so `OneSignal.Location` works without extra setup. If your app does not use location features, you can exclude the native location module from iOS and Android builds with an MSBuild property in your app project:

```xml
<PropertyGroup>
  <OneSignalDisableLocation>true</OneSignalDisableLocation>
</PropertyGroup>
```

When disabled, `OneSignal.Location.RequestPermission()` and `OneSignal.Location.IsShared = value` no-op on native builds without the location module, and `OneSignal.Location.IsShared` returns `false`.

For regular development, make sure the property is set for the app build that consumes the SDK. If you are building from source with project references or scripts, pass the property to the `dotnet build` command so it applies to the referenced SDK projects too:

```sh
dotnet build -f net10.0-ios -p:OneSignalDisableLocation=true
dotnet build -f net10.0-android -p:OneSignalDisableLocation=true
```

In CI, include the `OneSignalDisableLocation` value in build cache keys, or clean build outputs when toggling it. This avoids restoring stale iOS app bundles, Android intermediates, or `bin`/`obj` outputs that were produced with the location module enabled.

This is an MSBuild-only setting; Gradle properties are not supported for disabling the .NET SDK location module.

#### Disable In-App Messages Module

By default, `OneSignalSDK.DotNet` includes OneSignal's native in-app messages module. If your app does not use in-app messages, you can exclude it from iOS and Android builds with an MSBuild property in your app project:

```xml
<PropertyGroup>
  <OneSignalDisableInAppMessages>true</OneSignalDisableInAppMessages>
</PropertyGroup>
```

This also removes the in-app message web view from your app binary, which some App Store reviewers flag.

When disabled, `OneSignal.InAppMessages` methods log a warning and do nothing, in-app message events never fire, and `OneSignal.InAppMessages.Paused` returns `true`.

As with the location module, pass the property to `dotnet build` when building from source, and include it in CI build cache keys or clean build outputs when toggling it:

```sh
dotnet build -f net10.0-ios -p:OneSignalDisableInAppMessages=true
dotnet build -f net10.0-android -p:OneSignalDisableInAppMessages=true
```

#### Change Log

See this repository's [release tags](https://github.com/OneSignal/OneSignal-DotNet-SDK/releases) for a complete change log of every released version.

#### Support

Please visit this repository's [Github issue tracker](https://github.com/OneSignal/OneSignal-DotNet-SDK/issues) for feature requests and bug reports related specificly to the SDK.

For account issues and support please contact OneSignal support from the [OneSignal.com](https://onesignal.com) dashboard.

#### Sample Project

Install [dotnet 10 or later](https://dotnet.microsoft.com/en-us/download)

Use the OneSignalDev app to test the OneSignal functionality.

For Android you need a `google-services.json` file from Firebase. Place it above the repo root and run the setup script:

```
google-services.json
OneSignal-DotNet-SDK/
```

Then from the repo root: `./setup-devapp.sh`

Run iOS like so: `dotnet build -t:Run -f net10.0-ios`
For Android, run: `dotnet build -t:Run -f net10.0-android`

#### Targets:

- .NET 10.0 for Android (`net10.0-android`)
- .NET 10.0 for iOS (`net10.0-ios`)

#### Supports:

- iOS 15.0 and higher.
- Android 5.0 (API Level 21) and higher.
- Multi-platform App UI (MAUI) applications.
