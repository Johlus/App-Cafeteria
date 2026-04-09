using AppCafeteria.Models;
using AppCafeteria.Services;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;
using System.Threading.Tasks;

namespace AppCafeteria.Controllers;

public class AdminReporteVentasController : Microsoft.Maui.Controls.BindableObject, IDisposable
{
    public ObservableCollection<Pedido> ReportePedidos { get; set; } = new();
    private System.Timers.Timer _refreshTimer;
    
    private decimal _ingresosTotales;
    public decimal IngresosTotales
    {
        get => _ingresosTotales;
        set { _ingresosTotales = value; OnPropertyChanged(); }
    }

    private int _ordenesHoy;
    public int OrdenesHoy
    {
        get => _ordenesHoy;
        set { _ordenesHoy = value; OnPropertyChanged(); }
    }

    public ICommand VerDetalleCommand { get; }

    public AdminReporteVentasController()
    {
        _ = LoadReportDataAsync();
        VerDetalleCommand = new Command<Pedido>(OnVerDetalle);

        // Configurar Refresh Automático cada 20 segundos
        _refreshTimer = new System.Timers.Timer(20000);
        _refreshTimer.Elapsed += async (s, e) => await LoadReportDataAsync();
        _refreshTimer.AutoReset = true;
        _refreshTimer.Enabled = true;
    }

    public void Dispose()
    {
        _refreshTimer?.Stop();
        _refreshTimer?.Dispose();
    }

    private async void OnVerDetalle(Pedido pedido)
    {
        if (pedido == null) return;
        await Shell.Current.GoToAsync($"DetalleTicketPage?id={pedido.Id}");
    }

    private async Task LoadReportDataAsync()
    {
        try
        {
            await Task.Run(async () => 
            {
                // Cargar usuarios para mapeo
                var usuariosResponse = await SupabaseService.Client.From<Usuario>().Get();
                var usuarios = usuariosResponse.Models;

                var response = await SupabaseService.Client.From<Pedido>()
                    .Order("fecha", Postgrest.Constants.Ordering.Descending)
                    .Get();
                
                var pedidos = response.Models;

                // Mapear nombres
                foreach (var p in pedidos)
                {
                    p.ClienteNombre = usuarios.FirstOrDefault(u => u.Id == p.UsuarioId)?.Nombre ?? "Invitado";
                }

                var hoyCount = pedidos.Count(p => p.Fecha.Date == DateTime.Today);
                var ingresos = pedidos.Where(p => p.EstadoString != "Cancelado").Sum(p => p.Total);

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    ReportePedidos.Clear();
                    foreach (var p in pedidos)
                    {
                        ReportePedidos.Add(p);
                    }

                    OrdenesHoy = hoyCount;
                    IngresosTotales = ingresos;
                });
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error cargando reporte: {ex.Message}");
        }
    }
}