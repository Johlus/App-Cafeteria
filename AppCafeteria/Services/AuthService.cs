using AppCafeteria.Models;
using System.Diagnostics;

namespace AppCafeteria.Services;

public class AuthService
{
    private static AuthService? _instance;
    public static AuthService Instance => _instance ??= new AuthService();

    public Usuario? UsuarioActual { get; private set; }

    // --- Lógica de Vigilante Global de Pedidos ---
    private IDispatcherTimer? _vigilanteTimer;
    private string? _ultimoEstadoConocido;
    private string? _ultimoPedidoId;

    private AuthService() { }

    public async Task<bool> SincronizarUsuarioAsync()
    {
        try
        {
            var user = SupabaseService.Client.Auth.CurrentUser;
            if (user == null) return false;

            var nombre = "";
            if (user.UserMetadata?.ContainsKey("full_name") == true) nombre = user.UserMetadata["full_name"]?.ToString();
            else if (user.UserMetadata?.ContainsKey("name") == true) nombre = user.UserMetadata["name"]?.ToString();

            var fotoUrl = "";
            if (user.UserMetadata?.ContainsKey("avatar_url") == true) fotoUrl = user.UserMetadata["avatar_url"]?.ToString();
            else if (user.UserMetadata?.ContainsKey("picture") == true) fotoUrl = user.UserMetadata["picture"]?.ToString();

            var response = await SupabaseService.Client.From<Usuario>().Where(u => u.Id == user.Id).Get();
            var existente = response.Models.FirstOrDefault();
            
            if (existente != null)
            {
                if (string.IsNullOrEmpty(existente.Nombre)) existente.Nombre = nombre ?? "";
                if (string.IsNullOrEmpty(existente.FotoUrl)) existente.FotoUrl = fotoUrl ?? "";
                UsuarioActual = existente;
            }
            else
            {
                UsuarioActual = new Usuario { Id = user.Id, Email = user.Email ?? "", Nombre = nombre ?? "", FotoUrl = fotoUrl ?? "", RolString = "Cliente" };
            }

            await SupabaseService.Client.From<Usuario>().Upsert(UsuarioActual);
            
            // SI ES CLIENTE, ENCENDER VIGILANTE
            if (UsuarioActual.RolString == "Cliente")
            {
                MainThread.BeginInvokeOnMainThread(IniciarVigilanteGlobal);
            }

            return true;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"DEBUG ERROR AUTH: {ex.Message}");
            return false;
        }
    }

    public void IniciarVigilanteGlobal()
    {
        if (_vigilanteTimer != null) return;

        _vigilanteTimer = Application.Current?.Dispatcher.CreateTimer();
        if (_vigilanteTimer != null)
        {
            _vigilanteTimer.Interval = TimeSpan.FromSeconds(20); // Un poco más de margen para no saturar
            _vigilanteTimer.Tick += async (s, e) => await RevisarPedidosActivosAsync();
            _vigilanteTimer.Start();
            Debug.WriteLine("[VIGILANTE] Motor global iniciado.");
        }
    }

    private async Task RevisarPedidosActivosAsync()
    {
        if (UsuarioActual == null) return;

        try
        {
            // Consultar el pedido más reciente que NO esté entregado ni cancelado
            var response = await SupabaseService.Client.From<Pedido>()
                .Where(p => p.UsuarioId == UsuarioActual.Id)
                .Order("fecha", Postgrest.Constants.Ordering.Descending)
                .Limit(1)
                .Get();

            var pedidoActivo = response.Models.FirstOrDefault();

            if (pedidoActivo != null)
            {
                // Si el pedido es distinto al que rastreábamos, resetear estado previo
                if (pedidoActivo.Id != _ultimoPedidoId)
                {
                    _ultimoPedidoId = pedidoActivo.Id;
                    _ultimoEstadoConocido = pedidoActivo.EstadoString;
                    return;
                }

                // Si el estado cambió, disparar notificación
                if (pedidoActivo.EstadoString != _ultimoEstadoConocido)
                {
                    var nuevoEstado = pedidoActivo.EstadoString;
                    _ultimoEstadoConocido = nuevoEstado;

                    await NotificationHelper.SendNotificationAsync(
                        "Actualización de tu Ritual",
                        $"Tu pedido #{pedidoActivo.Id.Substring(0,5)} ahora está: {nuevoEstado}");
                    
                    Debug.WriteLine($"[VIGILANTE] Cambio detectado: {nuevoEstado}");
                }
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[VIGILANTE ERROR] {ex.Message}");
        }
    }

    public void LimpiarSesion()
    {
        _vigilanteTimer?.Stop();
        _vigilanteTimer = null;
        UsuarioActual = null;
        _ultimoPedidoId = null;
        _ultimoEstadoConocido = null;
    }
}
