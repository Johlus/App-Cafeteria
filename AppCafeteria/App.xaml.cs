using AppCafeteria.Services;
using AppCafeteria.Models;

namespace AppCafeteria;

public partial class App : Application
{
	public App()
	{
		InitializeComponent();

		InitializeSupabase();
	}

	private async void InitializeSupabase()
	{
		try
		{
			await Services.SupabaseService.InitializeAsync();

			// Fase 3: Parche de datos temporal para Pain au Chocolat
			try
			{
				await SupabaseService.Client.From<Producto>()
					.Where(p => p.Nombre == "Pain au Chocolat")
					.Set(p => p.ImagenUrl, "https://www.aliceboulangerie.com.sg/wp-content/uploads/2023/01/Pain-Au-Chocolat-3--scaled.jpg")
					.Update();
			}
			catch { /* Ignorar si falla el parche temporal */ }
			
			// Escuchar cambios en la autenticación
			SupabaseService.Client.Auth.AddStateChangedListener(async (client, state) => 
			{
				if (state == Supabase.Gotrue.Constants.AuthState.SignedIn || state == Supabase.Gotrue.Constants.AuthState.TokenRefreshed)
				{
					await AuthService.Instance.SincronizarUsuarioAsync();
					
					// Login exitoso, ir al menú principal si estamos en la página de login
					await MainThread.InvokeOnMainThreadAsync(async () => 
					{
						if (Shell.Current.CurrentPage is Views.LoginPage)
						{
							await Shell.Current.GoToAsync("//ClientMenu");
						}
					});
				}
				else if (state == Supabase.Gotrue.Constants.AuthState.SignedOut)
				{
					AuthService.Instance.LimpiarSesion();
				}
			});

			// Chequeo inicial: si ya hay sesión activa al arrancar
			if (SupabaseService.Client.Auth.CurrentUser != null)
			{
				await AuthService.Instance.SincronizarUsuarioAsync();
			}
		}
		catch (Exception ex)
		{
			System.Diagnostics.Debug.WriteLine($"Error al inicializar Supabase: {ex.Message}");
		}
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		return new Window(new AppShell());
	}
}