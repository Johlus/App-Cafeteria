using AppCafeteria.Services;
using System.Windows.Input;

namespace AppCafeteria.Controllers;

public class ShellController : Microsoft.Maui.Controls.BindableObject
{
    private bool _isAdmin;
    public bool IsAdmin
    {
        get => _isAdmin;
        set { _isAdmin = value; OnPropertyChanged(); OnPropertyChanged(nameof(IsCliente)); }
    }

    public bool IsCliente => !IsAdmin;
    public ICommand LogoutCommand { get; }

    public ShellController()
    {
        // Por defecto lo pondremos como cliente para la prueba inicial
        IsAdmin = false;

        LogoutCommand = new Command(OnLogout);
        
        // Verificar si el usuario es Admin al iniciar el Shell
        CheckUserRole();
    }

    private async void CheckUserRole()
    {
        try
        {
            var user = SupabaseService.Client.Auth.CurrentUser;
            if (user != null)
            {
                // Aquí podrías buscar en tu tabla 'usuarios' si el rol es 'Admin'
                // Por ahora, si es el correo del desarrollador o admin
                // var profile = await SupabaseService.Client.From<Models.Usuario>().Where(u => u.Id == user.Id).Get();
                // IsAdmin = profile.Model?.Rol == "Admin";
            }
        }
        catch { }
    }

    private async void OnLogout()
    {
        try
        {
            await SupabaseService.Client.Auth.SignOut();
            await Shell.Current.GoToAsync("//login");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error al cerrar sesión: {ex.Message}");
            // Si falla Supabase, igual intentamos volver al login
            await Shell.Current.GoToAsync("//login");
        }
    }
}
