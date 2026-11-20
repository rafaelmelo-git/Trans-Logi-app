using Trans_logi.Helpers;
using Trans_logi.Services.Auth;

namespace Trans_logi.Views.Auth;

public partial class PendingApprovalPage : ContentPage
{
    private readonly IAuthService _authService;

    public PendingApprovalPage(IAuthService authService)
    {
        InitializeComponent();
        _authService = authService;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        Conteudo.Opacity = 0;
        Conteudo.TranslationY = 16;
        await Task.WhenAll(
            Motion.FadeAsync(Conteudo, 1, 320, Easing.CubicOut),
            Motion.TranslateAsync(Conteudo, 0, 0, 320, Easing.CubicOut));
    }

    private async void OnSairClicked(object? sender, EventArgs e)
    {
        await _authService.SairAsync();
        Sessao.Encerrar();
        await Shell.Current.GoToAsync("//LoginPage");
    }
}
