using AppCafeteria.Models;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows.Input;

namespace AppCafeteria.Controllers;

public class AdminGestionPedidosController : Microsoft.Maui.Controls.BindableObject, IDisposable
{
    private List<Pedido> _pedidosBase = new();
    public ObservableCollection<Pedido> PedidosActivos { get; set; } = new();
    private System.Timers.Timer _refreshTimer;
    private string _filtroActual = "Todos";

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

        // Configurar Refresh Automático cada 8 segundos
        _refreshTimer = new System.Timers.Timer(8000);
        _refreshTimer.Elapsed += (s, e) => CargarPedidos();
        _refreshTimer.AutoReset = true;
        _refreshTimer.Enabled = true;
    }

    public void Dispose()
    {
        _refreshTimer?.Stop();
        _refreshTimer?.Dispose();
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
                // APLICAR FILTRO AUTOMÁTICAMENTE
                IEnumerable<Pedido> filtrados = _filtroActual switch
                {
                    "Pendientes" => _pedidosBase.Where(p => p.EstadoString == "Pendiente"),
                    "En Proceso" => _pedidosBase.Where(p => p.EstadoString == "En Preparación" || p.EstadoString == "En Entrega"),
                    _ => _pedidosBase // "Todos"
                };

                var listaFiltrada = filtrados.ToList();

                // SINCRONIZACIÓN QUIRÚRGICA:
                // 1. Si no hay nada, cargamos todo por primera vez
                if (PedidosActivos.Count == 0)
                {
                    foreach (var p in listaFiltrada) PedidosActivos.Add(p);
                    return;
                }

                // 2. Si ya hay datos, solo actualizamos los que cambiaron (como el estado)
                foreach (var pNuevo in listaFiltrada)
                {
                    var existente = PedidosActivos.FirstOrDefault(p => p.Id == pNuevo.Id);
                    if (existente != null)
                    {
                        // Sincronizar estado (ahora avisará a la UI gracias a INotifyPropertyChanged)
                        if (existente.EstadoString != pNuevo.EstadoString)
                        {
                            existente.EstadoString = pNuevo.EstadoString;
                        }

                        // Sincronizar nombre (por si acaso)
                        if (existente.ClienteNombre != pNuevo.ClienteNombre)
                        {
                            existente.ClienteNombre = pNuevo.ClienteNombre;
                        }
                    }
                    else
                    {
                        // Si entró un pedido nuevo que no teníamos bajo este filtro
                        // Buscamos su posición correcta para no perder el orden
                        int targetIndex = listaFiltrada.IndexOf(pNuevo);
                        if (targetIndex >= 0 && targetIndex <= PedidosActivos.Count)
                            PedidosActivos.Insert(targetIndex, pNuevo);
                        else
                            PedidosActivos.Add(pNuevo);
                    }
                }

                // 3. Quitar pedidos que ya no deben estar (porque cambiaron de estado o fueron borrados)
                for (int i = PedidosActivos.Count - 1; i >= 0; i--)
                {
                    if (!listaFiltrada.Any(p => p.Id == PedidosActivos[i].Id))
                    {
                        PedidosActivos.RemoveAt(i);
                    }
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
        _filtroActual = categoria; // Guardar el filtro para el auto-refresco

        // Actualizar Colores
        ColorTodos = categoria == "Todos" ? Colors.White : Colors.Transparent;
        ColorPendientes = categoria == "Pendientes" ? Colors.White : Colors.Transparent;
        ColorProceso = categoria == "En Proceso" ? Colors.White : Colors.Transparent;

        // Forzar un refresco inmediato aplicando el nuevo filtro
        CargarPedidos();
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

                // --- INTEGRACIÓN AZURE PUSH ---
                // Notificamos a Azure sobre el cambio para cumplir con el requisito de infraestructura
                _ = AppCafeteria.Services.AzureService.NotificarCambioEstadoAzure(pedido.Id, pedido.EstadoString);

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
