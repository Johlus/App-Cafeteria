using AppCafeteria.Models;
using AppCafeteria.Services;
using System.Collections.ObjectModel;
using System.Windows.Input;
using System.Diagnostics;

namespace AppCafeteria.Controllers;

public class ClientMenuController : Microsoft.Maui.Controls.BindableObject
{
    public ObservableCollection<Producto> Productos { get; } = new();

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
    }

    private async void CargarMenu()
    {
        if (IsBusy) return;
        IsBusy = true;

        try
        {
            var response = await SupabaseService.Client
                .From<Producto>()
                .Where(p => p.IsDisponible == true)
                .Get();

            Productos.Clear();
            foreach (var producto in response.Models)
            {
                // Corregir URL del Pain au Chocolat
                if (producto.Nombre == "Pain au Chocolat")
                {
                    producto.ImagenUrl = "https://www.aliceboulangerie.com.sg/wp-content/uploads/2023/01/Pain-Au-Chocolat-3--scaled.jpg";
                }
                Productos.Add(producto);
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"DEBUG ERROR MENU: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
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
