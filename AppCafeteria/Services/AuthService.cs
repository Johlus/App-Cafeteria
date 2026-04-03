using AppCafeteria.Models;
using System.Diagnostics;

namespace AppCafeteria.Services;

public class AuthService
{
    private static AuthService? _instance;
    public static AuthService Instance => _instance ??= new AuthService();

    public Usuario? UsuarioActual { get; private set; }

    private AuthService() { }

    public async Task<bool> SincronizarUsuarioAsync()
    {
        try
        {
            var user = SupabaseService.Client.Auth.CurrentUser;
            if (user == null)
            {
                Debug.WriteLine("DEBUG AUTH: No hay usuario actual en Supabase Client.");
                return false;
            }

            // Extraer metadatos de Google (intentando varias claves comunes)
            var nombre = "";
            if (user.UserMetadata?.ContainsKey("full_name") == true) nombre = user.UserMetadata["full_name"]?.ToString();
            else if (user.UserMetadata?.ContainsKey("name") == true) nombre = user.UserMetadata["name"]?.ToString();

            var fotoUrl = "";
            if (user.UserMetadata?.ContainsKey("avatar_url") == true) fotoUrl = user.UserMetadata["avatar_url"]?.ToString();
            else if (user.UserMetadata?.ContainsKey("picture") == true) fotoUrl = user.UserMetadata["picture"]?.ToString();

            Debug.WriteLine($"DEBUG AUTH: Capturado de Google -> Nombre: {nombre}, Email: {user.Email}");

            // Buscar si ya existe para preservar campos locales (teléfono, dirección)
            var response = await SupabaseService.Client
                .From<Usuario>()
                .Where(u => u.Id == user.Id)
                .Get();
            
            var existente = response.Models.FirstOrDefault();
            
            if (existente != null)
            {
                // Actualizar solo lo que viene de Google si está vacío localmente
                if (string.IsNullOrEmpty(existente.Nombre)) existente.Nombre = nombre ?? "";
                if (string.IsNullOrEmpty(existente.FotoUrl)) existente.FotoUrl = fotoUrl ?? "";
                if (string.IsNullOrEmpty(existente.Email)) existente.Email = user.Email ?? "";
                
                UsuarioActual = existente;
            }
            else
            {
                // Crear nuevo perfil
                UsuarioActual = new Usuario
                {
                    Id = user.Id,
                    Email = user.Email ?? "",
                    Nombre = nombre ?? "",
                    FotoUrl = fotoUrl ?? "",
                    RolString = "Cliente"
                };
            }

            // Ejecutar Upsert (INSERT o UPDATE según la PK 'id')
            await SupabaseService.Client.From<Usuario>().Upsert(UsuarioActual);
            
            Debug.WriteLine($"DEBUG AUTH: Usuario {UsuarioActual.Nombre} ({UsuarioActual.Id}) guardado en Supabase.");
            return true;
        }
        catch (Postgrest.Exceptions.PostgrestException pgEx)
        {
            Debug.WriteLine($"DEBUG ERROR SUPABASE (SincronizarUsuario): {pgEx.Message}");
            Debug.WriteLine($"CUERPO ERROR: {pgEx.Reason}");
            return false;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"DEBUG ERROR AUTH: Error crítico en sincronización: {ex.Message}");
            Debug.WriteLine($"DETALLES: {ex.InnerException?.Message}");
            Debug.WriteLine($"STACKTRACE: {ex.StackTrace}");
            return false;
        }
    }

    public void LimpiarSesion()
    {
        UsuarioActual = null;
    }
}
