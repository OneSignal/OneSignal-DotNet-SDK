using System.Text.Json;
using CommunityToolkit.Maui;
using MauiIcons.Material;
using OneSignalDemo.Pages;
using OneSignalDemo.Services;
using OneSignalDemo.ViewModels;
using OneSignalSDK.DotNet;
using OneSignalSDK.DotNet.Core.LiveActivities;
using OsLogLevel = OneSignalSDK.DotNet.Core.Debug.LogLevel;
#if ANDROID
using AndroidX.AppCompat.Content.Res;
#endif
#if ANDROID || IOS
using Microsoft.Maui.Handlers;
#endif

namespace OneSignalDemo;

public static class MauiProgram
{
    public const string DefaultAppId = "1154c350-e715-4b71-a58b-1b84b6745baa";

    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();

        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit(options =>
                // Top-anchored so a dialog doesn't move while open; a moving
                // dialog desyncs XCUITest frames from the rendered layout.
                options.SetPopupDefaults(
                    new DefaultPopupSettings
                    {
                        VerticalOptions = LayoutOptions.Start,
                        Margin = new Thickness(16, 24),
                    }
                )
            )
            .UseMaterialMauiIcons()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("GoogleSansFlex-Regular.ttf", "GoogleSansFlex");
                fonts.AddFont("GoogleSansFlex-Medium.ttf", "GoogleSansFlexMedium");
                fonts.AddFont("GoogleSansFlex-SemiBold.ttf", "GoogleSansFlexSemiBold");
                fonts.AddFont("GoogleSansFlex-Bold.ttf", "GoogleSansFlexBold");
                fonts.AddFont("DroidSansMono.ttf", "DroidSansMono");
            })
            .ConfigureMauiHandlers(handlers =>
            {
#if ANDROID
                SwitchHandler.Mapper.AppendToMapping("ThumbShadow", (handler, _) =>
                {
                    var context = handler.PlatformView.Context;
                    if (context is null)
                    {
                        return;
                    }

                    var thumb = AppCompatResources.GetDrawable(
                        context,
                        global::OneSignalDemo.Resource.Drawable.switch_thumb_white_shadow
                    );
                    if (thumb is null)
                    {
                        return;
                    }

                    handler.PlatformView.ThumbTintList = null;
                    handler.PlatformView.ThumbDrawable = thumb.Mutate();
                });

                // Inputs sit inside a Border that draws the outline.
                EntryHandler.Mapper.AppendToMapping("Borderless", (handler, _) =>
                {
                    handler.PlatformView.Background = null;
                    handler.PlatformView.SetPadding(0, 0, 0, 0);
                });
                EditorHandler.Mapper.AppendToMapping("Borderless", (handler, _) =>
                {
                    handler.PlatformView.Background = null;
                    handler.PlatformView.SetPadding(0, 0, 0, 0);
                });
#endif

#if IOS
                // MAUI iOS attaches a default UIToolbar `inputAccessoryView`
                // (a blue rounded "Done" affordance) above the on-screen
                // keyboard for every Entry/Editor. Its tap target sits in
                // the same on-screen Y range as the bottom-aligned confirm
                // button of taller popups (e.g. multi-row input dialogs),
                // and XCUITest tap routing happily hands the touch to the
                // accessory view, which only dismisses the keyboard — the
                // popup's confirm button never receives the click. Removing
                // the accessory view restores normal hit-testing and matches
                // the React Native demo's behavior (RN doesn't attach one
                // by default).
                EntryHandler.Mapper.AppendToMapping("RemoveInputAccessoryView", (handler, _) =>
                {
                    handler.PlatformView.InputAccessoryView = null;
                    handler.PlatformView.BorderStyle = UIKit.UITextBorderStyle.None;
                });
                EditorHandler.Mapper.AppendToMapping("RemoveInputAccessoryView", (handler, _) =>
                    handler.PlatformView.InputAccessoryView = null
                );
                ButtonHandler.Mapper.AppendToMapping("ShrinkTitleToFit", (handler, _) =>
                {
                    var label = handler.PlatformView.TitleLabel;
                    label.Lines = 1;
                    label.AdjustsFontSizeToFitWidth = true;
                    label.MinimumScaleFactor = 0.6f;
                });
#endif
            });

        // Register services
        builder.Services.AddSingleton<PreferencesService>();
        builder.Services.AddSingleton<OneSignalApiService>();
        builder.Services.AddSingleton<AppViewModel>();
        builder.Services.AddTransient<MainPage>();
        builder.Services.AddSingleton<App>();

        var app = builder.Build();

        // Load .env file for API keys
        DotEnv.Load();

        var envAppId = DotEnv.Get("ONESIGNAL_APP_ID").Trim();
        var appId = envAppId.Length > 0 ? envAppId : DefaultAppId;

        var prefs = app.Services.GetRequiredService<PreferencesService>();
        var apiService = app.Services.GetRequiredService<OneSignalApiService>();
        apiService.SetAppId(appId);

        OneSignal.Debug.LogLevel = OsLogLevel.VERBOSE;
        OneSignal.ConsentRequired = prefs.ConsentRequired;
        OneSignal.ConsentGiven = prefs.PrivacyConsent;
        OneSignal.Initialize(appId);

#if IOS
        OneSignal.LiveActivities.SetupDefault(
            new LiveActivitySetupOptions { EnablePushToStart = true, EnablePushToUpdate = true }
        );
        PopupKeyboardAvoider.Install();
#endif

        // Register observers
        var jsonOpts = new JsonSerializerOptions { WriteIndented = true };
        OneSignal.InAppMessages.WillDisplay += (s, e) =>
            LogService.Show($"IAM willDisplay: {e.Message.MessageId}");
        OneSignal.InAppMessages.DidDisplay += (s, e) =>
            LogService.Show($"IAM didDisplay: {e.Message.MessageId}");
        OneSignal.InAppMessages.WillDismiss += (s, e) =>
            LogService.Show($"IAM willDismiss: {e.Message.MessageId}");
        OneSignal.InAppMessages.DidDismiss += (s, e) =>
            LogService.Show($"IAM didDismiss: {e.Message.MessageId}");
        OneSignal.InAppMessages.Clicked += (s, e) =>
            LogService.Show($"IAM click: {e.Message.MessageId}");

        OneSignal.Notifications.Clicked += (_, e) =>
        {
            LogService.Show(
                $"Notif click: {e.Notification.NotificationId ?? "null"} {e.Notification.Title ?? ""}"
            );

            // Uncomment to see the full event object
            // Console.WriteLine($"[OneSignal] click event: {JsonSerializer.Serialize(e, jsonOpts)}");
        };

        OneSignal.Notifications.WillDisplay += (_, e) =>
        {
            LogService.Show(
                $"Notif willDisplay: {e.Notification.NotificationId ?? "null"} {e.Notification.Title ?? ""}"
            );

            // Uncomment to see the full event object
            // Console.WriteLine(
            //     $"[OneSignal] will display event: {JsonSerializer.Serialize(e.Notification, jsonOpts)}"
            // );

            // Uncomment to test preventing the default display behavior.
            // e.PreventDefault();

            // Call this after PreventDefault() (within about 25 seconds) to force display.
            // e.Notification.display();

            // Example with a delay (assumes PreventDefault() was called).
            // Console.WriteLine("[OneSignal] Forcing notification display in 24 seconds");
            // _ = Task.Run(async () =>
            // {
            //     for (var seconds = 24; seconds > 0; seconds--)
            //     {
            //         Console.WriteLine($"[OneSignal] Displaying notification in {seconds} seconds");
            //         await Task.Delay(TimeSpan.FromSeconds(1));
            //     }
            //
            //     Console.WriteLine("[OneSignal] Displaying notification");
            //     e.Notification.display();
            // });
        };

        // Restore SDK state from prefs (after Initialize)
        OneSignal.InAppMessages.Paused = prefs.IamPaused;
        OneSignal.Location.IsShared = prefs.LocationShared;

        // Fetch tooltips in background
        _ = Task.Run(async () => await OneSignalDemo.Services.TooltipHelper.Instance.InitAsync());

        return app;
    }
}
