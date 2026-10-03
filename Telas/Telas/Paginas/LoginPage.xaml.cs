namespace Telas.Paginas;

public partial class LoginPage : ContentPage
{
    public LoginPage()
    {
        InitializeComponent();
    }

    private async void OnGoogleTapped(object? sender, TappedEventArgs e)
    {
        // PROVISÓRIO: ainda não existe autenticação real.
        // Quando o backend estiver pronto, aqui entra o login com Google
        // (WebAuthenticator + validação no servidor). Em caso de falha:
        //   LoginError.IsVisible = true;
        LoginError.IsVisible = false;

        await Shell.Current.GoToAsync("//HomePage");
    }
}
