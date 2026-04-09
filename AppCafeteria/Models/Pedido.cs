using System.Collections.ObjectModel;
using Postgrest.Attributes;
using Postgrest.Models;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Newtonsoft.Json;

namespace AppCafeteria.Models;

public enum OrderStatus
{
    Pendiente,
    EnPreparacion,
    EnEntrega,
    Entregado,
    Cancelado
}

[Table("pedidos")]
public class Pedido : BaseModel, INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    [PrimaryKey("id")]
    public string Id { get; set; } = string.Empty;

    [Column("usuario_id")]
    public string UsuarioId { get; set; } = string.Empty;

    [Column("fecha")]
    public DateTime Fecha { get; set; } = DateTime.Now;

    [Column("total")]
    public decimal Total { get; set; }

    private string _estadoString = "Pendiente";
    [Column("estado")]
    public string EstadoString 
    { 
        get => _estadoString; 
        set { _estadoString = value; OnPropertyChanged(); OnPropertyChanged(nameof(Estado)); OnPropertyChanged(nameof(EstadoTexto)); } 
    }

    [Column("tipo_entrega")]
    public string TipoEntrega { get; set; } = "Comer aquí";

    [Column("iva")]
    public decimal Iva { get; set; }

    private string _clienteNombre = "Invitado";
    [JsonIgnore]
    public string ClienteNombre 
    { 
        get => _clienteNombre; 
        set { _clienteNombre = value; OnPropertyChanged(); } 
    }

    [JsonIgnore]
    public OrderStatus Estado
    {
        get => EstadoString switch
        {
            "En Preparación" => OrderStatus.EnPreparacion,
            "En Entrega" => OrderStatus.EnEntrega,
            "Entregado" => OrderStatus.Entregado,
            "Cancelado" => OrderStatus.Cancelado,
            _ => OrderStatus.Pendiente
        };
        set => EstadoString = value switch
        {
            OrderStatus.EnPreparacion => "En Preparación",
            OrderStatus.EnEntrega => "En Entrega",
            OrderStatus.Entregado => "Entregado",
            OrderStatus.Cancelado => "Cancelado",
            _ => "Pendiente"
        };
    }

    [JsonIgnore]
    public ObservableCollection<DetallePedido> Detalles { get; set; } = new();
    
    [JsonIgnore]
    public string EstadoTexto => EstadoString;
}

[Table("detalle_pedidos")]
public class DetallePedido : BaseModel, INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    [PrimaryKey("id")]
    public string Id { get; set; } = string.Empty;

    [Column("pedido_id")]
    public string PedidoId { get; set; } = string.Empty;

    [Column("producto_id")]
    public string ProductoId { get; set; } = string.Empty;

    [Column("producto_nombre")]
    public string ProductoNombre { get; set; } = string.Empty;

    [JsonIgnore]
    public string ImagenUrl { get; set; } = string.Empty;

    private int _cantidad;
    [Column("cantidad")]
    public int Cantidad
    {
        get => _cantidad;
        set 
        { 
            _cantidad = value; 
            OnPropertyChanged(); 
            OnPropertyChanged(nameof(Subtotal)); 
        }
    }

    [Column("precio_unitario")]
    public decimal PrecioUnitario { get; set; }

    [Column("notas")]
    public string Notas { get; set; } = string.Empty;

    [JsonIgnore]
    public decimal Subtotal => Cantidad * PrecioUnitario;
}
