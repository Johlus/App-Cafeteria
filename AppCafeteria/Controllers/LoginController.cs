using AppCafeteria.Models;
using AppCafeteria.Services;
using System.Windows.Input;
using System.Diagnostics;

namespace AppCafeteria.Controllers;

public class LoginController : Microsoft.Maui.Controls.BindableObject
{
    private bool _isBusy;
    public bool IsBusy
    {
        get => _isBusy;
        set { _isBusy = value; OnPropertyChanged(); OnPropertyChanged(nameof(IsNotBusy)); }
    }

    public bool IsNotBusy => !IsBusy;

    public ICommand LoginWithGoogleCommand { get; }

    public LoginController()
    {
        LoginWithGoogleCommand = new Command(OnLoginWithGoogle);
    }

    private async void OnLoginWithGoogle()
    {
        if (IsBusy) return;
        IsBusy = true;

        Debug.WriteLine("DEBUG: Intentando iniciar sesión con Google...");
        try
        {
            var auth = SupabaseService.Client.Auth;
            var state = await auth.SignIn(Supabase.Gotrue.Constants.Provider.Google, new Supabase.Gotrue.SignInOptions
            {
                RedirectTo = "appcafeteria://callback"
            });
            
            var url = state?.Uri;
            if (url != null)
            {
                await Launcher.Default.OpenAsync(url);
            }
        }
        catch (Exception ex)
        {
            await Shell.Current.CurrentPage.DisplayAlert("Error", $"No pudimos iniciar tu ritual: {ex.Message}", "OK");
            IsBusy = false;
        }
        // No ponemos IsBusy = false aquí porque esperamos a que la app se reactive al volver del navegador
    }
}
