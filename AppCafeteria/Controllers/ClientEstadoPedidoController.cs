using AppCafeteria.Models;
using AppCafeteria.Services;
using System.Diagnostics;
using System.Windows.Input;

namespace AppCafeteria.Controllers;

public class ClientEstadoPedidoController : Microsoft.Maui.Controls.BindableObject, IDisposable
{
    private Pedido? _ultimoPedido;
    private System.Timers.Timer _refreshTimer;
    public Pedido? UltimoPedido
    {
        get => _ultimoPedido;
        set 
        { 
            _ultimoPedido = value; 
            OnPropertyChanged(); 
            OnPropertyChanged(nameof(TienePedidoActivo)); 
            OnPropertyChanged(nameof(CanCancel)); 
            OnPropertyChanged(nameof(TiempoEstimado));
        }
    }

    private string _direccionEntrega = "Cargando...";
    public string DireccionEntrega
    {
        get => _direccionEntrega;
        set { _direccionEntrega = value; OnPropertyChanged(); }
    }

    public bool TienePedidoActivo => UltimoPedido != null && 
                                     UltimoPedido.Estado != OrderStatus.Entregado && 
                                     UltimoPedido.Estado != OrderStatus.Cancelado;

    public bool CanCancel => UltimoPedido != null && 
                             (UltimoPedido.Estado == OrderStatus.Pendiente || 
                              UltimoPedido.Estado == OrderStatus.EnPreparacion);

    public string TiempoEstimado => TienePedidoActivo ? "12 - 15 MIN" : "N/A";

    private bool _isBusy;
    public bool IsBusy
    {
        get => _isBusy;
        set { _isBusy = value; OnPropertyChanged(); }
    }

    public ICommand CancelOrderCommand { get; }

    public ClientEstadoPedidoController()
    {
        CancelOrderCommand = new Command(OnCancelOrder);
        CargarDatos();

        // Configurar Refresh Automático cada 6 segundos
        _refreshTimer = new System.Timers.Timer(6000);
        _refreshTimer.Elapsed += (s, e) => {
            if (TienePedidoActivo)
            {
                CargarDatos();
            }
        };
        _refreshTimer.AutoReset = true;
        _refreshTimer.Enabled = true;
    }

    public void Dispose()
    {
        _refreshTimer?.Stop();
        _refreshTimer?.Dispose();
    }

    private async void OnCancelOrder()
    {
        if (UltimoPedido == null) return;

        bool confirm = await Shell.Current.DisplayAlert("Ritual", "¿Deseas cancelar tu pedido actual?", "Sí, cancelar", "No");
        if (confirm)
        {
            try
            {
                // Notificar al Admin antes de guardar en DB (para capturar el nombre del cliente del perfil cargado)
                var nombreCliente = AuthService.Instance.UsuarioActual?.Nombre ?? "Un cliente";
                _ = AzureService.NotificarCancelacionAzure(nombreCliente, UltimoPedido.Id);

                UltimoPedido.Estado = OrderStatus.Cancelado;
                await SupabaseService.Client.From<Pedido>().Update(UltimoPedido);
                await Shell.Current.DisplayAlert("Ritual", "Tu pedido ha sido cancelado.", "OK");
                await Shell.Current.GoToAsync("//ClientHistorial");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"DEBUG ERROR CANCEL: {ex.Message}");
                await Shell.Current.DisplayAlert("Error", "No pudimos cancelar el pedido. Intenta de nuevo.", "OK");
            }
        }
    }

    public async void CargarDatos()
    {
        IsBusy = true;
        try
        {
            var user = SupabaseService.Client.Auth.CurrentUser;
            if (user == null) return;

            var userResponse = await SupabaseService.Client.From<Usuario>().Where(u => u.Id == user.Id).Get();
            var perfil = userResponse.Models.FirstOrDefault();
            
            var response = await SupabaseService.Client
                .From<Pedido>()
                .Where(p => p.UsuarioId == user.Id)
                .Order("fecha", Postgrest.Constants.Ordering.Descending)
                .Limit(1)
                .Get();

            var ultimo = response.Models.FirstOrDefault();

            MainThread.BeginInvokeOnMainThread(() =>
            {
                DireccionEntrega = string.IsNullOrEmpty(perfil?.Direccion) ? "Pendiente de configurar en Mi Perfil" : perfil.Direccion;
                UltimoPedido = ultimo;
            });
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"DEBUG ERROR ESTADO: {ex.Message}");
        }
        finally
        {
            MainThread.BeginInvokeOnMainThread(() => { IsBusy = false; });
        }
    }
}
