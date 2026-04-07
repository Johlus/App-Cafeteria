using AppCafeteria.Models;
using System.Windows.Input;

namespace AppCafeteria.Controllers;

[QueryProperty(nameof(OrderId), "id")]
public class DetalleTicketController : Microsoft.Maui.Controls.BindableObject
{
    private Pedido _pedidoActual;
    public Pedido PedidoActual
    {
        get => _pedidoActual;
        set 
        { 
            _pedidoActual = value; 
            OnPropertyChanged(); 
            // NOTIFICAR DEPENDIENTES INMEDIATAMENTE
            OnPropertyChanged(nameof(Iva));
            OnPropertyChanged(nameof(SubtotalSinIva));
            OnPropertyChanged(nameof(TotalGeneral));
            OnPropertyChanged(nameof(GridHeight));
        }
    }

    private string _nombreCliente = "Cargando...";
    public string NombreCliente
    {
        get => _nombreCliente;
        set { _nombreCliente = value; OnPropertyChanged(); }
    }

    private string _orderId;
    public string OrderId
    {
        get => _orderId;
        set 
        { 
            _orderId = value; 
            OnPropertyChanged(); // NOTIFICACIÓN CRÍTICA PARA EL XAML
            System.Diagnostics.Debug.WriteLine($"[TICKET] ID Recibido por parámetro: {value}");
            if (!string.IsNullOrEmpty(value)) LoadOrder(value);
        }
    }

    public decimal Iva => PedidoActual?.Iva ?? 0;
    public decimal SubtotalSinIva => (PedidoActual?.Total ?? 0) - (PedidoActual?.Iva ?? 0);
    public decimal TotalGeneral => PedidoActual?.Total ?? 0;

    public double GridHeight => 50 + ((PedidoActual?.Detalles?.Count ?? 0) * 100);

    public ICommand PrintCommand { get; }
    public ICommand ShareCommand { get; }

    public DetalleTicketController()
    {
        PrintCommand = new Command(async () => await Shell.Current.DisplayAlert("Imprimir", "Enviando ritual a la impresora...", "OK"));
        ShareCommand = new Command(async () => await Shell.Current.DisplayAlert("Compartir", "Preparando ticket para compartir...", "OK"));
    }

    private async void LoadOrder(string id)
    {
        try 
        {
            // 1. Cargar el Maestro del Pedido
            var responsePedido = await AppCafeteria.Services.SupabaseService.Client
                .From<Pedido>()
                .Where(p => p.Id == id)
                .Single();

            if (responsePedido != null)
            {
                MainThread.BeginInvokeOnMainThread(() => {
                    PedidoActual = responsePedido;
                });

                // 2. Cargar el Cliente (Relacional)
                var responseUsuario = await AppCafeteria.Services.SupabaseService.Client
                    .From<Usuario>()
                    .Where(u => u.Id == responsePedido.UsuarioId)
                    .Single();

                if (responseUsuario != null)
                {
                    MainThread.BeginInvokeOnMainThread(() => {
                        NombreCliente = responseUsuario.Nombre;
                    });
                }

                // 3. Cargar los Detalles del Pedido
                var responseDetalles = await AppCafeteria.Services.SupabaseService.Client
                    .From<DetallePedido>()
                    .Where(d => d.PedidoId == id)
                    .Get();

                if (responseDetalles.Models != null)
                {
                    MainThread.BeginInvokeOnMainThread(() => {
                        PedidoActual.Detalles.Clear();
                        foreach (var detalle in responseDetalles.Models)
                        {
                            PedidoActual.Detalles.Add(detalle);
                        }
                        
                        // TELEMETRIA REQUERIDA POR EL PLAN
                        System.Diagnostics.Debug.WriteLine($"[TICKET DEBUG] Cliente: {NombreCliente}");
                        System.Diagnostics.Debug.WriteLine($"[TICKET DEBUG] Entrega: {PedidoActual.TipoEntrega} | IVA: {PedidoActual.Iva}");
                        System.Diagnostics.Debug.WriteLine($"[TICKET DEBUG] Desglose Rows: {PedidoActual.Detalles.Count}");
                        
                        // Forzar refresco de propiedades calculadas
                        OnPropertyChanged(nameof(Iva));
                        OnPropertyChanged(nameof(SubtotalSinIva));
                        OnPropertyChanged(nameof(TotalGeneral));
                        OnPropertyChanged(nameof(GridHeight));
                    });
                }
            }
            else 
            {
                System.Diagnostics.Debug.WriteLine($"[TICKET] No se encontró el pedido con ID: {id}");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[TICKET] ERROR CRÍTICO: {ex.Message}");
        }
    }
}
