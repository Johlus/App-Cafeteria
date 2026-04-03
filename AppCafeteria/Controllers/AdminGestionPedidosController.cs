using AppCafeteria.Models;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows.Input;

namespace AppCafeteria.Controllers;

public class AdminGestionPedidosController : Microsoft.Maui.Controls.BindableObject
{
    public ObservableCollection<Pedido> PedidosActivos { get; set; } = new();
    
    public ICommand UpdateStatusCommand { get; }
    public ICommand VerDetalleCommand { get; }

    public AdminGestionPedidosController()
    {
        CargarPedidos();
        UpdateStatusCommand = new Command<Pedido>(OnUpdateStatus);
        VerDetalleCommand = new Command<Pedido>(OnVerDetalle);
    }

    public async void CargarPedidos()
    {
        try
        {
            var response = await AppCafeteria.Services.SupabaseService.Client
                .From<Pedido>()
                .Order("fecha", Postgrest.Constants.Ordering.Descending)
                .Get();

            var results = response.Models;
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

                // Refrescar la lista local
                var index = PedidosActivos.IndexOf(pedido);
                if (index != -1)
                {
                    PedidosActivos[index] = pedido;
                }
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
        await Shell.Current.GoToAsync($"//DetalleTicket?id={pedido.Id}");
    }
}