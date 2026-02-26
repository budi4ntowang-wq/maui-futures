using Foundation;
using UIKit;
using UserNotifications;
using Microsoft.Maui;
using Microsoft.Maui.Hosting;

namespace MauiFutures.Platforms.iOS;

[Register("AppDelegate")]
public class AppDelegate : MauiUIApplicationDelegate
{
    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();

    public override bool FinishedLaunching(UIApplication application, NSDictionary launchOptions)
    {
        // Request notification permissions
        UNUserNotificationCenter.Current.RequestAuthorization(
            UNAuthorizationOptions.Alert | UNAuthorizationOptions.Badge | UNAuthorizationOptions.Sound,
            (granted, error) => { });

        return base.FinishedLaunching(application, launchOptions);
    }
}
