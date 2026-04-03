using AppCafeteria.Models;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace AppCafeteria.Controllers;

public class AdminMenuController : Microsoft.Maui.Controls.BindableObject
{
    public ObservableCollection<Producto> Productos { get; set; } = new();
    
    public ICommand AddProductCommand { get; }
    public ICommand EditProductCommand { get; }
    public ICommand DeleteProductCommand { get; }

    public AdminMenuController()
    {
        LoadInventory();
        AddProductCommand = new Command(OnAddProduct);
        EditProductCommand = new Command<Producto>(OnEditProduct);
        DeleteProductCommand = new Command<Producto>(OnDeleteProduct);
    }

    private void LoadInventory()
    {
        Productos.Add(new Producto 
        { 
            Id = "1", 
            Nombre = "Artisanal Avocado Toast", 
            Descripcion = "Freshly smashed Hass avocados on toasted sourdough, topped with organic poached eggs.", 
            Precio = 14.50m, 
            ImagenUrl = "https://lh3.googleusercontent.com/aida-public/AB6AXuBLGCQlVaFFm0977UUcIx2Mba4AlzrcPeoLT0xUVv6VypUb8cI0e2INagmorn9fVAkxTKg9poKmFpzduvs43AeQpo2k11yvoa5F32QDjRGREaEJNxV_wZDUsdGd_Kos46OE5kUglmShjl85TboN3_1BrsadYfP4NNytjwTMYG-YpbXrWU2eDOLZVueV0vnDZ9dd8abP_i2vK2fqlV7A11pfC5yeJdtvM-tIb_XNvW0BR0mk6qaJxjh1l2BY5mTCalt-BNo9auaOcSI",
            IsDisponible = true
        });
        Productos.Add(new Producto 
        { 
            Id = "2", 
            Nombre = "Smoked Salmon Bagel", 
            Descripcion = "Hand-rolled everything bagel with Atlantic smoked salmon and whipped cream cheese.", 
            Precio = 16.00m, 
            ImagenUrl = "https://lh3.googleusercontent.com/aida-public/AB6AXuDA_M3Ppy5YgTNI5khWugtSWZwkm-Ug9XrsyI0h0gHsx1ccrQ8atmfJY0RM0l5rjpmJqYwz867Cfx0dxWRpYOHLBbgSo-q9JSx8e0tEJgmIoc_aBtOpY2PVHVyCrNsI6YgaV-Xjbh7N-A0OrTs50W3jY5PAY-c4En5kEB0QKd8gHJ94r4SLfCx7u6NbcYMuDIOIyGbcaCxQcCgvNuWjOtkR-_4YaMq86CQu_Mxb41Ynkb1ifa1r9z_WVAPG_GLPFq1w8w2TuwABAVk",
            IsDisponible = false
        });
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
            Productos.Remove(producto);
        }
    }
}