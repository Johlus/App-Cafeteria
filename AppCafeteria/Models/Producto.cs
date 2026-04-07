using Postgrest.Attributes;
using Postgrest.Models;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace AppCafeteria.Models;

[Table("productos")]
public class Producto : BaseModel, INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    [PrimaryKey("id")]
    public string Id { get; set; } = string.Empty;

    [Column("nombre")]
    public string Nombre { get; set; } = string.Empty;

    [Column("descripcion")]
    public string Descripcion { get; set; } = string.Empty;

    [Column("precio")]
    public decimal Precio { get; set; }

    [Column("imagen_url")]
    public string ImagenUrl { get; set; } = string.Empty;

    [Column("is_disponible")]
    public bool IsDisponible { get; set; } = true;

    // Propiedades para la UI (no mapeadas a DB)
    private int _cantidad = 1;
    
    [JsonIgnore]
    [Newtonsoft.Json.JsonIgnore]
    public int Cantidad
    {
        get => _cantidad;
        set { _cantidad = value; OnPropertyChanged(); }
    }

    private string _notas = string.Empty;
    
    [JsonIgnore]
    [Newtonsoft.Json.JsonIgnore]
    public string Notas
    {
        get => _notas;
        set { _notas = value; OnPropertyChanged(); }
    }
}
