using Postgrest.Attributes;
using Postgrest.Models;

namespace AppCafeteria.Models;

public enum UserRole
{
    Admin,
    Cliente
}

[Table("usuarios")]
public class Usuario : BaseModel
{
    [PrimaryKey("id")]
    public string Id { get; set; } = string.Empty;

    [Column("nombre")]
    public string Nombre { get; set; } = string.Empty;

    [Column("email")]
    public string Email { get; set; } = string.Empty;

    [Column("foto_url")]
    public string FotoUrl { get; set; } = string.Empty;

    [Column("telefono")]
    public string Telefono { get; set; } = string.Empty;

    [Column("direccion")]
    public string Direccion { get; set; } = string.Empty;

    [Column("rol")]
    public string RolString { get; set; } = "Cliente";

    [Newtonsoft.Json.JsonIgnore]
    public UserRole Rol => RolString == "Admin" ? UserRole.Admin : UserRole.Cliente;
}