using AppCafeteria.Views;

namespace AppCafeteria;

public partial class AppShell : Shell
{
	public AppShell()
	{
		InitializeComponent();
        
        Routing.RegisterRoute(nameof(DetalleTicketPage), typeof(DetalleTicketPage));
	}
}
