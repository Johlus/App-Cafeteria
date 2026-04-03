using AppCafeteria.Controllers;
using AppCafeteria.Models;
using Syncfusion.Maui.DataGrid;

namespace AppCafeteria.Views;

public partial class ClientHistorialPedidosPage : ContentPage
{
    public ClientHistorialPedidosPage()
    {
        InitializeComponent();
    }

    private void OnDataGridSelectionChanged(object sender, DataGridSelectionChangedEventArgs e)
    {
        if (e.AddedRows.Count > 0 && e.AddedRows[0] is Pedido pedido)
        {
            if (BindingContext is ClientHistorialPedidosController controller)
            {
                controller.PedidoSeleccionado = pedido;
            }
            
            // Limpiar selección visual para permitir re-seleccionar si se vuelve
            if (sender is SfDataGrid dataGrid)
            {
                dataGrid.SelectedIndex = -1;
            }
        }
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is ClientHistorialPedidosController controller)
        {
            controller.CargarHistorial();
        }
    }
}
