using Android.App;
using Android.Content.PM;
using Android.OS;

namespace MauiFutures;

[Activity(Theme = "@style/Maui.SplashTheme", 
          MainLauncher = true,
          LaunchMode = LaunchMode.SingleTop,
          ConfigurationChanges = ConfigChanges.ScreenSize | 
                                ConfigChanges.Orientation | 
                                ConfigChanges.UiMode | 
                                ConfigChanges.ScreenLayout | 
                                ConfigChanges.SmallestScreenSize | 
                                ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        
        // Enable WebView debugging for development
        #if DEBUG
        Android.Webkit.WebView.SetWebContentsDebuggingEnabled(true);
        #endif
    }
}
