using AppCafeteria.Models;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows.Input;

namespace AppCafeteria.Controllers;

public class AdminGestionPedidosController : Microsoft.Maui.Controls.BindableObject
{
    private List<Pedido> _pedidosBase = new();
    public ObservableCollection<Pedido> PedidosActivos { get; set; } = new();

    private Color _colorTodos = Colors.White;
    public Color ColorTodos { get => _colorTodos; set { _colorTodos = value; OnPropertyChanged(); } }

    private Color _colorPendientes = Colors.Transparent;
    public Color ColorPendientes { get => _colorPendientes; set { _colorPendientes = value; OnPropertyChanged(); } }

    private Color _colorProceso = Colors.Transparent;
    public Color ColorProceso { get => _colorProceso; set { _colorProceso = value; OnPropertyChanged(); } }

    public ICommand UpdateStatusCommand { get; }
    public ICommand VerDetalleCommand { get; }
    public ICommand FilterCommand { get; }

    public AdminGestionPedidosController()
    {
        CargarPedidos();
        UpdateStatusCommand = new Command<Pedido>(OnUpdateStatus);
        VerDetalleCommand = new Command<Pedido>(OnVerDetalle);
        FilterCommand = new Command<string>(OnFilter);
    }

    public async void CargarPedidos()
    {
        try
        {
            // Cargar usuarios primero para el mapeo
            var usuariosResponse = await AppCafeteria.Services.SupabaseService.Client
                .From<Usuario>()
                .Get();
            var usuarios = usuariosResponse.Models;

            var response = await AppCafeteria.Services.SupabaseService.Client
                .From<Pedido>()
                .Order("fecha", Postgrest.Constants.Ordering.Descending)
                .Get();

            var results = response.Models;
            
            // Mapear nombres
            foreach (var p in results)
            {
                p.ClienteNombre = usuarios.FirstOrDefault(u => u.Id == p.UsuarioId)?.Nombre ?? "Invitado";
            }

            _pedidosBase = results.ToList();
            Debug.WriteLine($"[DEBUG ADMIN] Pedidos Totales cargados: {results.Count}");

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                PedidosActivos.Clear();
                foreach (var p in results)
                {
                    PedidosActivos.Add(p);
                }
            });
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[DEBUG ADMIN ERROR] Error al cargar pedidos: {ex.Message}");
        }
    }

    private void OnFilter(string categoria)
    {
        // Actualizar Colores
        ColorTodos = categoria == "Todos" ? Colors.White : Colors.Transparent;
        ColorPendientes = categoria == "Pendientes" ? Colors.White : Colors.Transparent;
        ColorProceso = categoria == "En Proceso" ? Colors.White : Colors.Transparent;

        PedidosActivos.Clear();
        IEnumerable<Pedido> filtrados = categoria switch
        {
            "Pendientes" => _pedidosBase.Where(p => p.EstadoString == "Pendiente"),
            "En Proceso" => _pedidosBase.Where(p => p.EstadoString == "En Preparación" || p.EstadoString == "En Entrega"),
            _ => _pedidosBase // "Todos"
        };

        foreach (var p in filtrados)
        {
            PedidosActivos.Add(p);
        }
    }

    private async void OnUpdateStatus(Pedido pedido)
    {
        if (pedido == null) return;

        string nextStatusLabel = pedido.Estado switch
        {
            OrderStatus.Pendiente => "En Preparación",
            OrderStatus.EnPreparacion => "En Entrega",
            OrderStatus.EnEntrega => "Entregado",
            _ => "Completado"
        };

        if (pedido.Estado == OrderStatus.Entregado || pedido.Estado == OrderStatus.Cancelado) 
        {
            await App.Current.MainPage.DisplayAlert("Gestión", "Este pedido ya ha finalizado su ciclo.", "OK");
            return;
        }

        bool confirm = await App.Current.MainPage.DisplayAlert("Actualizar Estado", $"¿Cambiar pedido #{pedido.Id} a {nextStatusLabel}?", "Sí", "No");
        if (confirm)
        {
            try
            {
                var originalStatus = pedido.EstadoString;
                pedido.Estado = pedido.Estado switch
                {
                    OrderStatus.Pendiente => OrderStatus.EnPreparacion,
                    OrderStatus.EnPreparacion => OrderStatus.EnEntrega,
                    OrderStatus.EnEntrega => OrderStatus.Entregado,
                    _ => pedido.Estado
                };

                Debug.WriteLine($"[DEBUG ADMIN] Actualizando pedido {pedido.Id} de {originalStatus} a {pedido.EstadoString}");
                await AppCafeteria.Services.SupabaseService.Client.From<Pedido>().Update(pedido);
                Debug.WriteLine($"[DEBUG ADMIN] Actualización exitosa en Supabase.");

                // Refrescar la lista completa desde el servidor para sincronizar
                CargarPedidos();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[DEBUG ADMIN ERROR] Error al actualizar estado: {ex.Message}");
                await App.Current.MainPage.DisplayAlert("Error", "No se pudo actualizar el estado en el servidor.", "OK");
            }
        }
    }

    private async void OnVerDetalle(Pedido pedido)
    {
        if (pedido == null) return;
        await Shell.Current.GoToAsync($"DetalleTicketPage?id={pedido.Id}");
    }
}