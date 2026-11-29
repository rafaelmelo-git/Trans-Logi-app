using Trans_logi.Helpers;
using Trans_logi.Services.Auth;
using Trans_logi.Services.Notifications;

namespace Trans_logi.Views.Auth;

public partial class PendingApprovalPage : ContentPage
{
    private readonly IAuthService _authService;
    private readonly IPushService _pushService;
    private bool _verificando;

    public PendingApprovalPage(IAuthService authService, IPushService pushService)
    {
        InitializeComponent();
        _authService = authService;
        _pushService = pushService;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        // Quando chega (ou é tocada) uma notificação, confere sozinho se já foi aprovado.
        _pushService.NotificacaoRecebida += OnNotificacao;

        Conteudo.Opacity = 0;
        Conteudo.TranslationY = 16;
        _ = Task.WhenAll(
            Motion.FadeAsync(Conteudo, 1, 320, Easing.CubicOut),
            Motion.TranslateAsync(Conteudo, 0, 0, 320, Easing.CubicOut));

        await VerificarAsync(mostrarAviso: false);
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _pushService.NotificacaoRecebida -= OnNotificacao;
    }

    private void OnNotificacao() =>
        MainThread.BeginInvokeOnMainThread(async () => await VerificarAsync(mostrarAviso: false));

    private async void OnVerificarClicked(object? sender, EventArgs e) =>
        await VerificarAsync(mostrarAviso: true);

    private async Task VerificarAsync(bool mostrarAviso)
    {
        if (_verificando)
            return;

        _verificando = true;
        BtnVerificar.IsEnabled = false;
        try
        {
            var usuario = await _authService.RecarregarUsuarioAsync();

            if (usuario is null)
            {
                if (mostrarAviso) MostrarAviso("Não foi possível consultar o seu cadastro. Tente novamente.");
                return;
            }

            if (usuario.Status == "ativo")
            {
                // Aprovado: o perfil que o administrador escolheu define as telas que aparecem.
                Sessao.Iniciar(usuario.Perfil);
                await Shell.Current.GoToAsync(Sessao.RotaInicial);
                return;
            }

            if (usuario.Status == "inativo")
            {
                MostrarAviso("Seu acesso está desativado. Fale com o administrador da sua empresa.");
                return;
            }

            if (mostrarAviso)
                MostrarAviso("Ainda aguardando aprovação. Tente de novo em instantes.");
        }
        catch (Exception)
        {
            if (mostrarAviso)
                MostrarAviso("Sem conexão. Verifique a internet e tente de novo.");
        }
        finally
        {
            _verificando = false;
            BtnVerificar.IsEnabled = true;
        }
    }

    private void MostrarAviso(string texto)
    {
        Aviso.Text = texto;
        Aviso.IsVisible = true;
    }

    private async void OnSairClicked(object? sender, EventArgs e)
    {
        // Tira o token deste aparelho do usuário ANTES de sair, para não receber avisos dele.
        try { await _pushService.RemoverDispositivoAsync(); } catch (Exception) { }

        await _authService.SairAsync();
        Sessao.Encerrar();
        await Shell.Current.GoToAsync("//LoginPage");
    }
}
