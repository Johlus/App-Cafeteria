using AppCafeteria.Models;
using AppCafeteria.Services;
using System.Windows.Input;
using System.Linq;

namespace AppCafeteria.Controllers;

public class AdminAltaMenuController : Microsoft.Maui.Controls.BindableObject, IQueryAttributable
{
    private Producto _productoActual = new();
    public Producto ProductoActual
    {
        get => _productoActual;
        set { _productoActual = value; OnPropertyChanged(); }
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.ContainsKey("id"))
        {
            var id = query["id"].ToString();
            if (!string.IsNullOrEmpty(id))
            {
                _ = LoadProductAsync(id);
            }
        }
        else
        {
            // Limpieza absoluta si no hay ID (nuevo registro)
            ProductoActual = new Producto();
            ImagenVisible = "";
            Stock = 12;
        }
    }

    private int _stock = 12;
    public int Stock
    {
        get => _stock;
        set { _stock = value; OnPropertyChanged(); }
    }

    private string _imagenVisible = "";
    public string ImagenVisible
    {
        get => _imagenVisible;
        set { _imagenVisible = value; OnPropertyChanged(); }
    }

    public ICommand SaveCommand { get; }
    public ICommand CancelCommand { get; }
    public ICommand IncreaseStockCommand { get; }
    public ICommand DecreaseStockCommand { get; }
    public ICommand PickImageCommand { get; }
    public ICommand ToggleDisponibilidadCommand { get; }

    public AdminAltaMenuController()
    {
        SaveCommand = new Command(OnSave);
        CancelCommand = new Command(OnCancel);
        IncreaseStockCommand = new Command(() => Stock++);
        DecreaseStockCommand = new Command(() => { if (Stock > 0) Stock--; });
        PickImageCommand = new Command(OnPickImage);
        ToggleDisponibilidadCommand = new Command<bool>((disp) => {
            ProductoActual.IsDisponible = disp;
            // Forzar notificación ya que ProductoActual es el mismo objeto
            OnPropertyChanged(nameof(ProductoActual));
        });
    }

    private async Task LoadProductAsync(string id)
    {
        try
        {
            var response = await SupabaseService.Client.From<Producto>().Where(p => p.Id == id).Get();
            var result = response.Models.FirstOrDefault();
            if (result != null)
            {
                ProductoActual = result;
                if (!string.IsNullOrEmpty(result.ImagenUrl))
                {
                    ImagenVisible = result.ImagenUrl;
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error cargando producto: {ex.Message}");
        }
    }

    private async void OnPickImage()
    {
        try
        {
            var result = await MediaPicker.Default.PickPhotoAsync();
            if (result != null)
            {
                // Guardar la ruta local temporalmente para mostrarla
                ImagenVisible = result.FullPath;
                ProductoActual.ImagenUrl = result.FullPath;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error eligiendo imagen: {ex.Message}");
        }
    }

    private async void OnSave()
    {
        try
        {
            // Validaciones básicas
            if (string.IsNullOrEmpty(ProductoActual.Nombre) || ProductoActual.Precio <= 0)
            {
                await App.Current.MainPage.DisplayAlert("Aviso", "Nombre y precio son obligatorios.", "OK");
                return;
            }

            // --- Lógica de Almacenamiento en la Nube Físico (v2 Robust) ---
            if (!string.IsNullOrEmpty(ProductoActual.ImagenUrl) && !ProductoActual.ImagenUrl.StartsWith("http"))
            {
                try
                {
                    byte[] bytes = File.ReadAllBytes(ProductoActual.ImagenUrl);
                    string extension = Path.GetExtension(ProductoActual.ImagenUrl);
                    string fileName = $"{Guid.NewGuid()}{extension}";
                    
                    // Configuración de subida para sobreescribir si fuera necesario
                    var options = new Supabase.Storage.FileOptions { Upsert = true };

                    // Subir a la cubeta "productos" en Supabase Storage
                    await SupabaseService.Client.Storage.From("productos").Upload(bytes, fileName, options);
                    
                    // Obtener la URL pública final
                    string publicUrl = SupabaseService.Client.Storage.From("productos").GetPublicUrl(fileName);
                    ProductoActual.ImagenUrl = publicUrl;
                    ImagenVisible = publicUrl;
                }
                catch (Exception exImg)
                {
                    System.Diagnostics.Debug.WriteLine($"Error subiendo imagen a Storage: {exImg.Message}");
                    await App.Current.MainPage.DisplayAlert("Error de Almacenamiento", "No se pudo subir la foto a Supabase. Verifica los permisos de la cubeta 'productos'. El registro no se guardará hasta corregirlo.", "OK");
                    return; // Bloqueamos el flujo para no guardar sin URL real
                }
            }

            // Redondear precio a 2 decimales
            ProductoActual.Precio = Math.Round(ProductoActual.Precio, 2);

            // Si es nuevo, generar ID si es necesario
            if (string.IsNullOrEmpty(ProductoActual.Id))
            {
                ProductoActual.Id = Guid.NewGuid().ToString();
            }

            await SupabaseService.Client.From<Producto>().Upsert(ProductoActual);

            await App.Current.MainPage.DisplayAlert("Éxito", "Platillo guardado en el catálogo.", "OK");
            
            // Limpiar formulario
            ProductoActual = new Producto();
            ImagenVisible = "";

            // Navegación absoluta para evitar basura en el stack
            await Shell.Current.GoToAsync("//AdminMenu");
        }
        catch (Exception ex)
        {
            await App.Current.MainPage.DisplayAlert("Error", $"No se pudo guardar: {ex.Message}", "OK");
        }
    }

    private async void OnCancel()
    {
        await Shell.Current.GoToAsync("//AdminMenu");
    }
}
