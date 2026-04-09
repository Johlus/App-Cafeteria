using AppCafeteria.Models;
using AppCafeteria.Services;
using System.Collections.ObjectModel;
using System.Windows.Input;
using System.Diagnostics;

namespace AppCafeteria.Controllers;

public class ClientMenuController : Microsoft.Maui.Controls.BindableObject, IDisposable
{
    public ObservableCollection<Producto> Productos { get; } = new();
    private System.Timers.Timer _refreshTimer;

    private bool _isBusy;
    public bool IsBusy
    {
        get => _isBusy;
        set { _isBusy = value; OnPropertyChanged(); }
    }

    public ICommand CargarMenuCommand { get; }
    public ICommand AgregarAlCarritoCommand { get; }
    public ICommand AumentarCantidadCommand { get; }
    public ICommand ReducirCantidadCommand { get; }

    public ClientMenuController()
    {
        CargarMenuCommand = new Command(CargarMenu);
        AgregarAlCarritoCommand = new Command<Producto>(OnAgregarAlCarrito);
        AumentarCantidadCommand = new Command<Producto>(OnAumentarCantidad);
        ReducirCantidadCommand = new Command<Producto>(OnReducirCantidad);

        CargarMenu();

        // Configurar Refresh Automático cada 10 segundos
        _refreshTimer = new System.Timers.Timer(10000);
        _refreshTimer.Elapsed += (s, e) => CargarMenu();
        _refreshTimer.AutoReset = true;
        _refreshTimer.Enabled = true;
    }

    public void Dispose()
    {
        _refreshTimer?.Stop();
        _refreshTimer?.Dispose();
    }

    private async void CargarMenu()
    {
        try
        {
            var response = await SupabaseService.Client
                .From<Producto>()
                .Get();

            var nuevosProductos = response.Models;

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                // SINCRONIZACIÓN QUIRÚRGICA:
                // 1. Si no hay nada, cargamos todo por primera vez
                if (Productos.Count == 0)
                {
                    foreach (var p in nuevosProductos) 
                    {
                        Productos.Add(p);
                    }
                    return;
                }

                // 2. Si ya hay datos, solo actualizamos lo que cambió (como disponibilidad o precio)
                foreach (var pNuevo in nuevosProductos)
                {
                    var existente = Productos.FirstOrDefault(p => p.Id == pNuevo.Id);
                    if (existente != null)
                    {
                        // Sincronizar campo por campo solo si cambiaron
                        if (existente.Nombre != pNuevo.Nombre) existente.Nombre = pNuevo.Nombre;
                        if (existente.Precio != pNuevo.Precio) existente.Precio = pNuevo.Precio;
                        if (existente.Descripcion != pNuevo.Descripcion) existente.Descripcion = pNuevo.Descripcion;
                        if (existente.IsDisponible != pNuevo.IsDisponible) existente.IsDisponible = pNuevo.IsDisponible;
                        
                        // Sincronizar imagen
                        if (existente.ImagenUrl != pNuevo.ImagenUrl) 
                        {
                            existente.ImagenUrl = pNuevo.ImagenUrl;
                        }
                    }
                    else
                    {
                        // Si el admin agregó un producto nuevo al menú mientras el cliente veía la pantalla
                        Productos.Add(pNuevo);
                    }
                }
                
                // 3. (Opcional) Quitar productos que ya no están en la DB
                var idsNuevos = nuevosProductos.Select(n => n.Id).ToList();
                for (int i = Productos.Count - 1; i >= 0; i--)
                {
                    if (!idsNuevos.Contains(Productos[i].Id))
                    {
                        Productos.RemoveAt(i);
                    }
                }
            });
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"DEBUG ERROR MENU SYNC: {ex.Message}");
        }
    }

    private void OnAumentarCantidad(Producto producto)
    {
        producto.Cantidad++;
    }

    private void OnReducirCantidad(Producto producto)
    {
        if (producto.Cantidad > 1)
        {
            producto.Cantidad--;
        }
    }

    private async void OnAgregarAlCarrito(Producto producto)
    {
        CartService.Instance.AgregarProducto(producto);
        await Shell.Current.DisplayAlert("Ritual", $"{producto.Nombre} ha sido agregado a tu selección.", "Aceptar");
    }
}
