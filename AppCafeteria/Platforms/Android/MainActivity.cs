using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using AppCafeteria.Services;

[assembly: UsesPermission(Android.Manifest.Permission.Internet)]
[assembly: UsesPermission(Android.Manifest.Permission.AccessNetworkState)]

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
        
        // Manejar el caso donde la app se abre por primera vez con el link
        ProcessIntent(Intent);
    }

    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        
        // Manejar el caso donde la app ya estaba abierta y vuelve del navegador
        ProcessIntent(intent);
    }

    private void ProcessIntent(Intent? intent)
    {
        var uri = intent?.Data;
        if (uri != null)
        {
            // En versiones recientes de Supabase, usamos este método para procesar la vuelta del navegador
            var uriString = uri.ToString();
            Task.Run(async () => {
                try {
                    // Inicializar la sesión con la URL recibida
                    await SupabaseService.Client.Auth.GetSessionFromUrl(new Uri(uriString));
                } catch (Exception ex) {
                    System.Diagnostics.Debug.WriteLine($"DEBUG ERROR AUTH: {ex.Message}");
                }
            });
        }
    }
}
