using AppCafeteria.Models;
using System.Collections.ObjectModel;
using System.Linq;

namespace AppCafeteria.Services;

public class CartService
{
    private static CartService? _instance;
    public static CartService Instance => _instance ??= new CartService();

    public ObservableCollection<DetallePedido> Detalles { get; } = new();

    public decimal Subtotal => Detalles.Sum(d => d.Subtotal);
    public decimal Total => Subtotal; // Podría sumarse algún costo de envío o servicio

    public void AgregarProducto(Producto producto)
    {
        var detalleExistente = Detalles.FirstOrDefault(d => d.ProductoId == producto.Id && d.Notas == producto.Notas);
        
        if (detalleExistente != null)
        {
            detalleExistente.Cantidad += producto.Cantidad;
            // Notificar cambio de subtotal si fuera necesario
        }
        else
        {
            Detalles.Add(new DetallePedido
            {
                ProductoId = producto.Id,
                ProductoNombre = producto.Nombre,
                ImagenUrl = producto.ImagenUrl,
                Cantidad = producto.Cantidad,
                PrecioUnitario = producto.Precio,
                Notas = producto.Notas
            });
        }
        
        // Resetear cantidad en el objeto producto para la siguiente selección
        producto.Cantidad = 1;
        producto.Notas = string.Empty;
    }

    public void QuitarDetalle(DetallePedido detalle)
    {
        Detalles.Remove(detalle);
    }

    public void LimpiarCarrito()
    {
        Detalles.Clear();
    }
}
