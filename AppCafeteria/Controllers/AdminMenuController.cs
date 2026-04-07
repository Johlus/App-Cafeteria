using AppCafeteria.Models;
using AppCafeteria.Services;
using System.Collections.ObjectModel;
using System.Windows.Input;
using System.Linq;

namespace AppCafeteria.Controllers;

public class AdminMenuController : Microsoft.Maui.Controls.BindableObject
{
    public ObservableCollection<Producto> Productos { get; set; } = new();
    
    public ICommand AddProductCommand { get; }
    public ICommand EditProductCommand { get; }
    public ICommand DeleteProductCommand { get; }

    public AdminMenuController()
    {
        _ = LoadInventoryAsync();
        AddProductCommand = new Command(OnAddProduct);
        EditProductCommand = new Command<Producto>(OnEditProduct);
        DeleteProductCommand = new Command<Producto>(OnDeleteProduct);
    }

    public async Task LoadInventoryAsync()
    {
        try
        {
            var response = await SupabaseService.Client.From<Producto>().Get();
            var list = response.Models;

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                Productos.Clear();
                foreach (var item in list)
                {
                    Productos.Add(item);
                }
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error cargando inventario: {ex.Message}");
        }
    }

    private async void OnAddProduct()
    {
        await Shell.Current.GoToAsync("//AdminAlta");
    }

    private async void OnEditProduct(Producto producto)
    {
        if (producto == null) return;
        await Shell.Current.GoToAsync($"//AdminAlta?id={producto.Id}");
    }

    private async void OnDeleteProduct(Producto producto)
    {
        if (producto == null) return;
        bool confirm = await App.Current.MainPage.DisplayAlert("Eliminar", $"¿Estás seguro de eliminar {producto.Nombre}?", "Eliminar", "Cancelar");
        if (confirm)
        {
            try
            {
                await SupabaseService.Client.From<Producto>().Where(p => p.Id == producto.Id).Delete();
                Productos.Remove(producto);
            }
            catch (Exception ex)
            {
                await App.Current.MainPage.DisplayAlert("Error", $"No se pudo eliminar el producto: {ex.Message}", "OK");
            }
        }
    }
}