using AppCafeteria.Models;
using Microsoft.Azure.NotificationHubs;
using System.Diagnostics;

namespace AppCafeteria.Services;

public class AuthService
{
    private static AuthService? _instance;
    public static AuthService Instance => _instance ??= new AuthService();

    public Usuario? UsuarioActual { get; private set; }

    // Azure Config (Mismas que el Admin)
    private const string HubName = "MorningRitual-hub";
    private const string ListenSas = "Endpoint=sb://MorningRitual-ns.servicebus.windows.net/;SharedAccessKeyName=DefaultListenSharedAccessSignature;SharedAccessKey=HdVAP5uhAKfvl/ZOnIjMI0zBuOXTOOUd/4mXgU/EXQM=";
    private NotificationHubClient _hubClient = NotificationHubClient.CreateClientFromConnectionString(ListenSas, HubName);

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

            var nombre = user.UserMetadata?.ContainsKey("full_name") == true ? user.UserMetadata["full_name"]?.ToString() : "Usuario";
            var fotoUrl = user.UserMetadata?.ContainsKey("avatar_url") == true ? user.UserMetadata["avatar_url"]?.ToString() : "";

            var response = await SupabaseService.Client.From<Usuario>().Where(u => u.Id == user.Id).Get();
            var existente = response.Models.FirstOrDefault();
            
            if (existente != null)
            {
                UsuarioActual = existente;
            }
            else
            {
                UsuarioActual = new Usuario { Id = user.Id, Email = user.Email ?? "", Nombre = nombre ?? "", FotoUrl = fotoUrl ?? "", RolString = "Cliente" };
            }

            await SupabaseService.Client.From<Usuario>().Upsert(UsuarioActual);
            
            // --- REGISTRO EN AZURE PARA TODOS LOS ROLES ---
            if (UsuarioActual.Rol == UserRole.Admin)
            {
                // Si es Admin, vigilamos todos los pedidos nuevos
                MainThread.BeginInvokeOnMainThread(IniciarVigilanteAdmin);
            }
            else
            {
                // Si es Cliente, vigilamos solo el estado de su propio pedido
                MainThread.BeginInvokeOnMainThread(IniciarVigilanteGlobal);
            }
            
            // Registramos el dispositivo independientemente del rol para recibir Pushes
            _ = RegistrarDispositivoEnAzure();

            return true;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"DEBUG ERROR AUTH: {ex.Message}");
            return false;
        }
    }

    private HashSet<string> _idsPedidosNotificados = new();
    private Dictionary<string, string> _estadosPedidosConocidos = new(); // Seguimiento de estados
    private bool _primerEscaneoAdmin = true;

    public void IniciarVigilanteAdmin()
    {
        if (_vigilanteTimer != null) return;
        _vigilanteTimer = Application.Current?.Dispatcher.CreateTimer();
        if (_vigilanteTimer != null)
        {
            _vigilanteTimer.Interval = TimeSpan.FromSeconds(15);
            _vigilanteTimer.Tick += async (s, e) => await RevisarNuevosPedidosAdminAsync();
            _vigilanteTimer.Start();
            Debug.WriteLine("[VIGILANTE ADMIN] Iniciado con seguimiento de nuevos y cancelados.");
        }
    }

    private async Task RevisarNuevosPedidosAdminAsync()
    {
        if (UsuarioActual?.Rol != UserRole.Admin) return;
        try
        {
            // Consultar todos los pedidos recientes (no solo pendientes) para ver cambios de estado
            var response = await SupabaseService.Client.From<Pedido>()
                .Order("fecha", Postgrest.Constants.Ordering.Descending)
                .Limit(20)
                .Get();

            var pedidosRecientes = response.Models;

            // Si es la primera vez, solo mapeamos el estado actual de todo
            if (_primerEscaneoAdmin)
            {
                foreach (var p in pedidosRecientes) 
                {
                    _idsPedidosNotificados.Add(p.Id);
                    _estadosPedidosConocidos[p.Id] = p.EstadoString;
                }
                _primerEscaneoAdmin = false;
                return;
            }

            foreach (var p in pedidosRecientes)
            {
                // CASO 1: PEDIDO NUEVO
                if (!_idsPedidosNotificados.Contains(p.Id))
                {
                    _idsPedidosNotificados.Add(p.Id);
                    _estadosPedidosConocidos[p.Id] = p.EstadoString;

                    if (p.EstadoString == "Pendiente")
                    {
                        var uResp = await SupabaseService.Client.From<Usuario>().Where(u => u.Id == p.UsuarioId).Get();
                        string nombre = uResp.Models.FirstOrDefault()?.Nombre ?? "Cliente";
                        await NotificationHelper.SendNotificationAsync("¡NUEVO PEDIDO!", $"Llegó el pedido de {nombre} (#{p.Id.Substring(0,5)})");
                    }
                }
                // CASO 2: CAMBIO A CANCELADO
                else if (_estadosPedidosConocidos.ContainsKey(p.Id))
                {
                    var estadoAnterior = _estadosPedidosConocidos[p.Id];
                    if (estadoAnterior != "Cancelado" && p.EstadoString == "Cancelado")
                    {
                        _estadosPedidosConocidos[p.Id] = "Cancelado";
                        var uResp = await SupabaseService.Client.From<Usuario>().Where(u => u.Id == p.UsuarioId).Get();
                        string nombre = uResp.Models.FirstOrDefault()?.Nombre ?? "Cliente";
                        await NotificationHelper.SendNotificationAsync("¡PEDIDO CANCELADO!", $"El cliente {nombre} canceló su orden #{p.Id.Substring(0,5)}");
                    }
                    _estadosPedidosConocidos[p.Id] = p.EstadoString;
                }
            }
        }
        catch (Exception ex) { Debug.WriteLine($"[VIGILANTE ADMIN ERROR] {ex.Message}"); }
    }

    private async Task RegistrarDispositivoEnAzure()
    {
        try
        {
            var tags = new List<string> { "usuario_" + UsuarioActual?.Id };
            
            if (UsuarioActual?.Rol == UserRole.Admin)
            {
                tags.Add("admin");
                Debug.WriteLine("[AZURE HUB] Asignando tag 'admin' al dispositivo.");
            }

            var installation = new Installation
            {
                InstallationId = UsuarioActual?.Id ?? Guid.NewGuid().ToString(),
                Platform = NotificationPlatform.Fcm,
                PushChannel = "DUMMY_TOKEN_FOR_NET10", 
                Tags = tags
            };

            await _hubClient.CreateOrUpdateInstallationAsync(installation);
            Debug.WriteLine($"[AZURE HUB] Dispositivo registrado exitosamente para {UsuarioActual?.Nombre} con {tags.Count} tags.");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[AZURE HUB ERROR] Error al registrar dispositivo: {ex.Message}");
        }
    }

    public void IniciarVigilanteGlobal()
    {
        if (_vigilanteTimer != null) return;
        _vigilanteTimer = Application.Current?.Dispatcher.CreateTimer();
        if (_vigilanteTimer != null)
        {
            _vigilanteTimer.Interval = TimeSpan.FromSeconds(20);
            _vigilanteTimer.Tick += async (s, e) => await RevisarPedidosActivosAsync();
            _vigilanteTimer.Start();
        }
    }

    private async Task RevisarPedidosActivosAsync()
    {
        if (UsuarioActual == null) return;
        try
        {
            var response = await SupabaseService.Client.From<Pedido>()
                .Where(p => p.UsuarioId == UsuarioActual.Id)
                .Order("fecha", Postgrest.Constants.Ordering.Descending)
                .Limit(1)
                .Get();

            var pedidoActivo = response.Models.FirstOrDefault();
            if (pedidoActivo != null)
            {
                if (pedidoActivo.Id != _ultimoPedidoId)
                {
                    _ultimoPedidoId = pedidoActivo.Id;
                    _ultimoEstadoConocido = pedidoActivo.EstadoString;
                    return;
                }

                if (pedidoActivo.EstadoString != _ultimoEstadoConocido)
                {
                    _ultimoEstadoConocido = pedidoActivo.EstadoString;
                    await NotificationHelper.SendNotificationAsync("The Morning Ritual", $"Tu pedido está {pedidoActivo.EstadoString}");
                }
            }
        }
        catch (Exception ex) { Debug.WriteLine($"[VIGILANTE ERROR] {ex.Message}"); }
    }

    public void LimpiarSesion()
    {
        _vigilanteTimer?.Stop();
        _vigilanteTimer = null;
        UsuarioActual = null;
    }
}
