using AppCafeteria.Models;
using AppCafeteria.Services;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace AppCafeteria.Controllers;

public class ClientCarritoController : Microsoft.Maui.Controls.BindableObject, IDisposable
{
    public ObservableCollection<DetallePedido> Detalles => CartService.Instance.Detalles;
    private System.Timers.Timer _refreshTimer;

    public decimal Subtotal => CartService.Instance.Subtotal;
    public decimal Total => CartService.Instance.Total;

    public decimal SubtotalBase => Math.Round(Total / 1.16m, 2);
    public decimal Iva => Math.Round(Total - SubtotalBase, 2);

    private string _metodoEntrega = "Comer aquí";
    public string MetodoEntrega
    {
        get => _metodoEntrega;
        set 
        { 
            _metodoEntrega = value; 
            OnPropertyChanged();
            OnPropertyChanged(nameof(EsParaLlevar));
            OnPropertyChanged(nameof(EsParaComerAqui));
        }
    }

    public bool EsParaLlevar => MetodoEntrega == "Para llevar";
    public bool EsParaComerAqui => MetodoEntrega == "Comer aquí";

    public ICommand CambiarMetodoCommand { get; }
    public ICommand ConfirmOrderCommand { get; }
    public ICommand RemoveItemCommand { get; }
    public ICommand AumentarCantidadCommand { get; }
    public ICommand ReducirCantidadCommand { get; }

    public ClientCarritoController()
    {
        CambiarMetodoCommand = new Command<string>(OnCambiarMetodo);
        ConfirmOrderCommand = new Command(OnRealizarPedido);
        RemoveItemCommand = new Command<DetallePedido>(OnRemoveItem);
        AumentarCantidadCommand = new Command<DetallePedido>(OnAumentarCantidad);
        ReducirCantidadCommand = new Command<DetallePedido>(OnReducirCantidad);

        Detalles.CollectionChanged += (s, e) => ActualizarTotales();

        // Configurar Refresh Automático cada 10 segundos para Sincronizar Precios
        _refreshTimer = new System.Timers.Timer(10000);
        _refreshTimer.Elapsed += (s, e) => SincronizarPreciosYDisponibilidad();
        _refreshTimer.AutoReset = true;
        _refreshTimer.Enabled = true;
    }

    public void Dispose()
    {
        _refreshTimer?.Stop();
        _refreshTimer?.Dispose();
    }

    private async void SincronizarPreciosYDisponibilidad()
    {
        if (Detalles.Count == 0) return;

        try
        {
            var response = await SupabaseService.Client.From<Producto>().Get();
            var productosActualizados = response.Models;

            bool huboCambios = false;
            var productosARemover = new List<DetallePedido>();

            foreach (var detalle in Detalles)
            {
                var pNuevo = productosActualizados.FirstOrDefault(p => p.Id == detalle.ProductoId);
                if (pNuevo != null)
                {
                    // 1. Sincronizar PRECIO si cambió
                    if (detalle.PrecioUnitario != pNuevo.Precio)
                    {
                        detalle.PrecioUnitario = pNuevo.Precio;
                        huboCambios = true;
                    }
                }
                else
                {
                    // 2. El producto ya NO EXISTE en la base de datos
                    productosARemover.Add(detalle);
                }
            }

            // Procesar eliminaciones
            if (productosARemover.Any())
            {
                await MainThread.InvokeOnMainThreadAsync(async () =>
                {
                    foreach (var p in productosARemover)
                    {
                        var nombre = p.ProductoNombre;
                        CartService.Instance.QuitarDetalle(p);
                        await Shell.Current.DisplayAlert("Producto No Disponible", $"Lo sentimos, '{nombre}' ya no forma parte de nuestro menú y ha sido retirado de tu selección.", "Aceptar");
                    }
                    ActualizarTotales();
                });
            }
            else if (huboCambios)
            {
                await MainThread.InvokeOnMainThreadAsync(() =>
                {
                    ActualizarTotales();
                });
                System.Diagnostics.Debug.WriteLine("[CARRITO SYNC] Precios actualizados automáticamente.");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[CARRITO SYNC ERROR] {ex.Message}");
        }
    }

    private void OnCambiarMetodo(string nuevoMetodo)
    {
        MetodoEntrega = nuevoMetodo;
    }

    private void ActualizarTotales()
    {
        OnPropertyChanged(nameof(Subtotal));
        OnPropertyChanged(nameof(Total));
        OnPropertyChanged(nameof(SubtotalBase));
        OnPropertyChanged(nameof(Iva));
    }

    private void OnAumentarCantidad(DetallePedido detalle)
    {
        detalle.Cantidad++;
        ActualizarTotales();
    }

    private async void OnReducirCantidad(DetallePedido detalle)
    {
        if (detalle.Cantidad > 1)
        {
            detalle.Cantidad--;
            ActualizarTotales();
        }
        else if (detalle.Cantidad == 1)
        {
            // Reducir a cero manda llamar a la rutina principal de eliminar
            OnRemoveItem(detalle);
        }
    }

    private async void OnRemoveItem(DetallePedido detalle)
    {
        bool confirm = await Shell.Current.DisplayAlert("Eliminar Producto", "¿Estás seguro que deseas eliminar este producto del carrito?", "Sí, eliminar", "Conservar");
        if (confirm)
        {
            CartService.Instance.QuitarDetalle(detalle);
        }
    }

    private async void OnRealizarPedido()
    {
        if (Detalles.Count == 0)
        {
            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                await Shell.Current.DisplayAlert("Ritual", "Tu selección está vacía. Agrega algo del menú para continuar.", "Aceptar");
            });
            return;
        }

        try
        {
            var user = SupabaseService.Client.Auth.CurrentUser;
            if (user == null)
            {
                await MainThread.InvokeOnMainThreadAsync(async () =>
                {
                    await Shell.Current.DisplayAlert("Ritual", "Debes iniciar sesión para realizar un pedido.", "Aceptar");
                });
                return;
            }

            // --- REFUERZO FASE 1: Asegurar que el perfil existe en public.usuarios ---
            bool syncOk = await AuthService.Instance.SincronizarUsuarioAsync();
            if (!syncOk)
            {
                throw new Exception("No pudimos vincular tu perfil de Google con nuestra base de datos. Por favor, revisa tu conexión.");
            }

            // --- REFUERZO FASE 2: Validar disponibilidad en tiempo real antes de pagar ---
            var productosIds = Detalles.Select(d => d.ProductoId).Distinct().ToList();
            var responseProductos = await SupabaseService.Client.From<Producto>().Get();
            var productosActualizados = responseProductos.Models;

            foreach (var detalle in Detalles)
            {
                var productoActual = productosActualizados.FirstOrDefault(p => p.Id == detalle.ProductoId);
                if (productoActual == null || !productoActual.IsDisponible)
                {
                    await MainThread.InvokeOnMainThreadAsync(async () =>
                    {
                        await Shell.Current.DisplayAlert("Producto Agotado", $"Lo sentimos, el producto '{detalle.ProductoNombre}' ya no se encuentra disponible. Por favor, retíralo de tu selección para continuar.", "Aceptar");
                    });
                    return;
                }
            }

            // --- NUEVA VALIDACIÓN: Teléfono y Dirección Obligatorios ---
            var usuarioLocal = AuthService.Instance.UsuarioActual;
            if (usuarioLocal == null || string.IsNullOrWhiteSpace(usuarioLocal.Telefono) || string.IsNullOrWhiteSpace(usuarioLocal.Direccion))
            {
                await MainThread.InvokeOnMainThreadAsync(async () =>
                {
                    await Shell.Current.DisplayAlert("Perfil Incompleto", "Para realizar un pedido, primero debes establecer tu teléfono y dirección en tu perfil.", "Ir al Perfil");
                    await Shell.Current.GoToAsync("//ClientPerfil");
                });
                return;
            }
            // ------------------------------------------------------------------------

            // 1. Crear el Pedido en Supabase
            decimal ivaCalculado = Math.Round(this.Total - (this.Total / 1.16m), 2);

            var nuevoPedido = new Pedido
            {
                UsuarioId = user.Id,
                Fecha = DateTime.Now,
                Total = this.Total,
                Iva = ivaCalculado,
                TipoEntrega = this.MetodoEntrega,
                Estado = OrderStatus.Pendiente
            };

            var pedidoResponse = await SupabaseService.Client.From<Pedido>().Insert(nuevoPedido);
            var pedidoGuardado = pedidoResponse.Models.FirstOrDefault();

            if (pedidoGuardado == null)
            {
                throw new Exception("Error al guardar el pedido en Supabase.");
            }

            // 2. Guardar los Detalles vinculados al Pedido
            var detallesAGuardar = new System.Collections.Generic.List<DetallePedido>();
            foreach (var d in Detalles)
            {
                d.PedidoId = pedidoGuardado.Id;
                detallesAGuardar.Add(d);
            }

            await SupabaseService.Client.From<DetallePedido>().Insert(detallesAGuardar);

            // 3. Notificar a Azure (para el Admin) y Localmente (para el Cliente)
            _ = AzureService.NotificarNuevoPedidoAzure(usuarioLocal.Nombre, this.Total);
            _ = NotificationHelper.SendNotificationAsync("The Morning Ritual", "¡Tu pedido ha sido enviado con éxito! Estamos preparando tu ritual.");

            // 4. Limpiar y Navegar en el hilo principal solo tras el éxito completo
            MainThread.BeginInvokeOnMainThread(async () =>
            {
                CartService.Instance.LimpiarCarrito();
                ActualizarTotales();
                
                // Navegación automática sin alertas previas
                await Shell.Current.GoToAsync("//ClientEstado");
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"DEBUG ERROR REALIZAR PEDIDO: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"DETALLES: {ex.InnerException?.Message}");
            System.Diagnostics.Debug.WriteLine($"STACKTRACE: {ex.StackTrace}");
            MainThread.BeginInvokeOnMainThread(async () =>
            {
                await Shell.Current.DisplayAlert("Error", "No pudimos procesar tu pedido. Inténtalo de nuevo.", "Aceptar");
            });
        }
    }
}
