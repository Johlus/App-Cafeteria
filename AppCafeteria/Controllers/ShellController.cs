using AppCafeteria.Services;
using System.Windows.Input;
using System.Linq;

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
        _ = RefreshUserRoleAsync();
    }

    public async Task RefreshUserRoleAsync()
    {
        try
        {
            var user = SupabaseService.Client.Auth.CurrentUser;
            if (user != null)
            {
                // Buscamos tu cuenta en la base de datos para extraer el campo "rol"
                var response = await SupabaseService.Client.From<AppCafeteria.Models.Usuario>()
                                                           .Where(u => u.Id == user.Id)
                                                           .Get();
                var profile = response.Models.FirstOrDefault();

                if (profile != null)
                {
                    // Determinar permisos dinámicos según lectura real
                    IsAdmin = profile.RolString == "Admin";
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error obteniendo rol: {ex.Message}");
        }
    }

    private async void OnLogout()
    {
        try
        {
            // Cerrar menú lateral por seguridad
            Shell.Current.FlyoutIsPresented = false;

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
