using Trans_logi.ViewModels.Auth;
namespace Trans_logi.Views.Auth;

public partial class LoginPage : ContentPage
{
	public LoginPage(LoginViewModel viewModel)
	{
        InitializeComponent();
		BindingContext = viewModel;
	}
}