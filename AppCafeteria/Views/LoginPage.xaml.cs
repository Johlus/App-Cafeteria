using AppCafeteria.Controllers;

namespace AppCafeteria.Views;

public partial class LoginPage : ContentPage
{
	public LoginPage()
	{
		InitializeComponent();
	}

    protected override void OnAppearing()
    {
        base.OnAppearing();
        // Resetear el estado de carga si regresamos al login
        if (BindingContext is LoginController loginVm)
        {
            loginVm.IsBusy = false;
        }
    }
}