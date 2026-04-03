using AppCafeteria.Models;
using System.Collections.ObjectModel;

namespace AppCafeteria.Controllers;

public class AdminReporteVentasController : Microsoft.Maui.Controls.BindableObject
{
    public ObservableCollection<Pedido> ReportePedidos { get; set; } = new();
    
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

    public AdminReporteVentasController()
    {
        LoadReportData();
    }

    private void LoadReportData()
    {
        IngresosTotales = 12480.00m;
        OrdenesHoy = 42;

        ReportePedidos.Add(new Pedido { Id = "MR-9281", UsuarioId = "Julian Prieto", Fecha = new DateTime(2023, 5, 24, 9, 15, 0), Estado = OrderStatus.Entregado, Total = 18.50m });
        ReportePedidos.Add(new Pedido { Id = "MR-9280", UsuarioId = "Maria Lopez", Fecha = new DateTime(2023, 5, 24, 8, 42, 0), Estado = OrderStatus.Entregado, Total = 24.00m });
        ReportePedidos.Add(new Pedido { Id = "MR-9279", UsuarioId = "Ricardo Castro", Fecha = new DateTime(2023, 5, 24, 8, 30, 0), Estado = OrderStatus.Cancelado, Total = 12.25m });
        ReportePedidos.Add(new Pedido { Id = "MR-9278", UsuarioId = "Sofia Mendez", Fecha = new DateTime(2023, 5, 24, 8, 12, 0), Estado = OrderStatus.Entregado, Total = 9.50m });
    }
}