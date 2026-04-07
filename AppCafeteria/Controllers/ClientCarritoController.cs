using AppCafeteria.Models;
using AppCafeteria.Services;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace AppCafeteria.Controllers;

public class ClientCarritoController : Microsoft.Maui.Controls.BindableObject
{
    public ObservableCollection<DetallePedido> Detalles => CartService.Instance.Detalles;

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

            // 3. Limpiar y Navegar en el hilo principal solo tras el éxito completo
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
