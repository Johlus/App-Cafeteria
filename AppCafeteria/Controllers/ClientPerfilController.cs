using AppCafeteria.Models;
using AppCafeteria.Services;
using System.Windows.Input;
using System.Diagnostics;

namespace AppCafeteria.Controllers;

public class ClientPerfilController : Microsoft.Maui.Controls.BindableObject
{
    private Usuario _usuarioActual = new();
    public Usuario UsuarioActual
    {
        get => _usuarioActual;
        set { _usuarioActual = value; OnPropertyChanged(); }
    }

    private bool _isBusy;
    public bool IsBusy
    {
        get => _isBusy;
        set { _isBusy = value; OnPropertyChanged(); }
    }

    public ICommand GuardarCambiosCommand { get; }
    public ICommand CancelCommand { get; }

    public ClientPerfilController()
    {
        GuardarCambiosCommand = new Command(OnGuardarCambios);
        CancelCommand = new Command(CargarPerfil);
        
        // Carga inicial
        CargarPerfil();
    }

    private async void CargarPerfil()
    {
        if (IsBusy) return;
        
        MainThread.BeginInvokeOnMainThread(() => IsBusy = true);

        try
        {
            // Primero intentar usar el usuario sincronizado en AuthService
            if (AuthService.Instance.UsuarioActual != null)
            {
                UsuarioActual = AuthService.Instance.UsuarioActual;
                Debug.WriteLine($"DEBUG PERFIL: Cargado desde AuthService: {UsuarioActual.Nombre}");
            }
            else
            {
                // Si no está en el service, intentar recuperarlo de Supabase
                var googleUser = SupabaseService.Client.Auth.CurrentUser;
                if (googleUser != null)
                {
                    var response = await SupabaseService.Client
                        .From<Usuario>()
                        .Where(u => u.Id == googleUser.Id)
                        .Get();

                    var perfil = response.Models.FirstOrDefault();
                    if (perfil != null)
                    {
                        UsuarioActual = perfil;
                        Debug.WriteLine($"DEBUG PERFIL: Cargado desde DB: {UsuarioActual.Nombre}");
                    }
                }
            }

            // Asegurar que campos opcionales no sean null para la UI
            if (UsuarioActual != null)
            {
                if (string.IsNullOrEmpty(UsuarioActual.Telefono)) UsuarioActual.Telefono = "";
                if (string.IsNullOrEmpty(UsuarioActual.Direccion)) UsuarioActual.Direccion = "";
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"DEBUG ERROR PERFIL: {ex.Message}");
        }
        finally
        {
            MainThread.BeginInvokeOnMainThread(() => IsBusy = false);
        }
    }

    private async void OnGuardarCambios()
    {
        if (IsBusy) return;

        if (string.IsNullOrEmpty(UsuarioActual.Telefono) || UsuarioActual.Telefono.Length != 10)
        {
            await Shell.Current.DisplayAlert("Error", "El número de teléfono debe constar exactamente de 10 dígitos", "Aceptar");
            return;
        }

        IsBusy = true;
        try
        {
            await SupabaseService.Client
                .From<Usuario>()
                .Update(UsuarioActual);

            await Shell.Current.DisplayAlert("Ritual Actualizado", "Tus datos han sido guardados con éxito.", "OK");
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert("Error", $"No pudimos guardar los cambios: {ex.Message}", "OK");
        }
        finally
        {
            IsBusy = false;
        }
    }
}
