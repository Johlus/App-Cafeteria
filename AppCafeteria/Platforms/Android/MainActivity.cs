using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using AppCafeteria.Services;

// Permisos declarados mediante atributos para evitar errores de validación XML
[assembly: UsesPermission(Android.Manifest.Permission.Internet)]
[assembly: UsesPermission(Android.Manifest.Permission.AccessNetworkState)]
[assembly: UsesPermission(Android.Manifest.Permission.Vibrate)]
[assembly: UsesPermission(Android.Manifest.Permission.ReceiveBootCompleted)]
[assembly: UsesPermission("android.permission.POST_NOTIFICATIONS")]

namespace AppCafeteria;

[Activity(Theme = "@style/Maui.MainTheme.NoActionBar", 
          Icon = "@mipmap/appicon", 
          RoundIcon = "@mipmap/appicon_round",
          MainLauncher = true, 
          LaunchMode = LaunchMode.SingleTop, 
          ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
[IntentFilter(new[] { Intent.ActionView },
              Categories = new[] { Intent.CategoryDefault, Intent.CategoryBrowsable },
              DataScheme = "appcafeteria",
              DataHost = "callback")]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        ProcessIntent(Intent);
    }

    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        ProcessIntent(intent);
    }

    private void ProcessIntent(Intent? intent)
    {
        var uri = intent?.Data;
        if (uri != null)
        {
            var uriString = uri.ToString();
            Task.Run(async () => {
                try {
                    await SupabaseService.Client.Auth.GetSessionFromUrl(new Uri(uriString));
                } catch (Exception ex) {
                    System.Diagnostics.Debug.WriteLine($"DEBUG ERROR AUTH: {ex.Message}");
                }
            });
        }
    }
}
