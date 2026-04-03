using AppCafeteria.Models;
using System.Windows.Input;

namespace AppCafeteria.Controllers;

[QueryProperty(nameof(ProductId), "id")]
public class AdminAltaMenuController : Microsoft.Maui.Controls.BindableObject
{
    private Producto _productoActual = new();
    public Producto ProductoActual
    {
        get => _productoActual;
        set { _productoActual = value; OnPropertyChanged(); }
    }

    private string _productId;
    public string ProductId
    {
        get => _productId;
        set 
        { 
            _productId = value; 
            if (!string.IsNullOrEmpty(value)) LoadProduct(value);
        }
    }

    private int _stock = 12;
    public int Stock
    {
        get => _stock;
        set { _stock = value; OnPropertyChanged(); }
    }

    public ICommand SaveCommand { get; }
    public ICommand CancelCommand { get; }
    public ICommand IncreaseStockCommand { get; }
    public ICommand DecreaseStockCommand { get; }

    public AdminAltaMenuController()
    {
        SaveCommand = new Command(OnSave);
        CancelCommand = new Command(OnCancel);
        IncreaseStockCommand = new Command(() => Stock++);
        DecreaseStockCommand = new Command(() => { if (Stock > 0) Stock--; });
    }

    private void LoadProduct(string id)
    {
        // Simulación de carga desde base de datos
        ProductoActual = new Producto
        {
            Id = id,
            Nombre = "Croissant de Almendras",
            Precio = 4.50m,
            Descripcion = "Delicioso croissant horneado con almendras tostadas.",
            IsDisponible = true
        };
        Stock = 8;
    }

    private async void OnSave()
    {
        await App.Current.MainPage.DisplayAlert("Éxito", "Platillo guardado en el catálogo.", "OK");
        await Shell.Current.GoToAsync("..");
    }

    private async void OnCancel()
    {
        await Shell.Current.GoToAsync("..");
    }
}