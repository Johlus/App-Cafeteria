using AppCafeteria.Models;
using AppCafeteria.Services;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows.Input;

namespace AppCafeteria.Controllers;

public class ClientHistorialPedidosController : Microsoft.Maui.Controls.BindableObject, IDisposable
{
    public ObservableCollection<Pedido> PedidosPasados { get; } = new();
    private System.Timers.Timer _refreshTimer;

    private Pedido? _pedidoActivo;
    public Pedido? PedidoActivo
    {
        get => _pedidoActivo;
        set 
        { 
            _pedidoActivo = value; 
            OnPropertyChanged();
            OnPropertyChanged(nameof(TienePedidoActivo));
        }
    }

    public bool TienePedidoActivo => PedidoActivo != null;

    private bool _isBusy;
    public bool IsBusy
    {
        get => _isBusy;
        set { _isBusy = value; OnPropertyChanged(); }
    }

    public bool NoTienePedidos => PedidosPasados.Count == 0 && !TienePedidoActivo && !IsBusy;

    private Pedido? _pedidoSeleccionado;
    public Pedido? PedidoSeleccionado
    {
        get => _pedidoSeleccionado;
        set 
        { 
            _pedidoSeleccionado = value; 
            OnPropertyChanged();
            if (value != null)
            {
                NavegarADetalle(value.Id);
            }
        }
    }

    private async void NavegarADetalle(string id)
    {
        // Navegar al detalle pasando el ID usando Shell routing para mantener la flecha de retroceso
        await Shell.Current.GoToAsync($"{nameof(AppCafeteria.Views.DetalleTicketPage)}?id={id}");
    }

    public ICommand RefreshCommand { get; }

    public ClientHistorialPedidosController()
    {
        RefreshCommand = new Command(CargarHistorial);
        CargarHistorial();

        // Configurar Refresh Automático cada 15 segundos
        _refreshTimer = new System.Timers.Timer(15000);
        _refreshTimer.Elapsed += (s, e) => CargarHistorial();
        _refreshTimer.AutoReset = true;
        _refreshTimer.Enabled = true;
    }

    public void Dispose()
    {
        _refreshTimer?.Stop();
        _refreshTimer?.Dispose();
    }

    public async void CargarHistorial()
    {
        if (IsBusy) return;
        IsBusy = true;

        try
        {
            var user = SupabaseService.Client.Auth.CurrentUser;
            if (user == null) return;

            var response = await SupabaseService.Client
                .From<Pedido>()
                .Where(p => p.UsuarioId == user.Id)
                .Order("fecha", Postgrest.Constants.Ordering.Descending)
                .Get();

            var results = response.Models;
            Debug.WriteLine($"[DEBUG HIS] Pedidos Totales: {results.Count}");

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                // Particionar resultados
                var activo = results.FirstOrDefault(p => 
                    p.Estado == OrderStatus.Pendiente || 
                    p.Estado == OrderStatus.EnPreparacion || 
                    p.Estado == OrderStatus.EnEntrega);

                var pasados = results.Where(p => 
                    p.Estado == OrderStatus.Entregado || 
                    p.Estado == OrderStatus.Cancelado).ToList();

                Debug.WriteLine($"[DEBUG HIS] Pedidos a mapear en el Grid: {pasados.Count}");

                PedidoActivo = activo;
                
                PedidosPasados.Clear();
                foreach (var p in pasados)
                {
                    PedidosPasados.Add(p);
                }
                
                ActualizarNotificaciones();
            });
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"DEBUG ERROR HISTORIAL: {ex.Message}");
        }
        finally
        {
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                IsBusy = false;
                ActualizarNotificaciones();
            });
        }
    }

    private void ActualizarNotificaciones()
    {
        OnPropertyChanged(nameof(NoTienePedidos));
    }
}
