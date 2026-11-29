using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Trans_logi.Services.Auth;
using Trans_logi.Services.Notifications;

namespace Trans_logi.ViewModels.Auth;

public partial class LoginViewModel : ObservableObject
{
    private readonly IAuthService _authService;
    private readonly IPushService _pushService;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NaoCarregando))]
    private bool carregando;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemMensagemErro))]
    private string? mensagemErro;

    public bool NaoCarregando => !Carregando;
    public bool TemMensagemErro => !string.IsNullOrEmpty(MensagemErro);

    public LoginViewModel(IAuthService authService, IPushService pushService)
    {
        _authService = authService;
        _pushService = pushService;
    }

    [RelayCommand]
    private async Task EntrarComGoogleAsync()
    {
        MensagemErro = null;
        Carregando = true;
        try
        {
            var usuario = await _authService.EntrarComGoogleAsync();

            if (usuario is null)
            {
                MensagemErro = "Não foi possível concluir o login. Tente novamente.";
                return;
            }

            // Conta desativada por um administrador
            if (usuario.Status == "inativo")
            {
                await _authService.SairAsync();
                Sessao.Encerrar();
                MensagemErro = "Seu acesso está desativado. Fale com o administrador da sua empresa.";
                return;
            }

            // Registra este aparelho para receber notificações (o administrador é avisado de novos
            // usuários; o usuário novo é avisado quando for aprovado). Uma falha aqui NUNCA bloqueia o login.
            try
            {
                await _pushService.RegistrarDispositivoAsync();
            }
            catch (Exception)
            {
            }

            // US16: usuário novo entra sempre como "aguardando_aprovacao"
            if (usuario.Status == "aguardando_aprovacao")
            {
                Sessao.Encerrar();
                await Shell.Current.GoToAsync("//PendingApprovalPage");
                return;
            }

            // O perfil vindo do banco decide quais abas e blocos aparecem.
            Sessao.Iniciar(usuario.Perfil);

            // US17: o Operador abre direto em Viagens; os demais perfis, na Home.
            await Shell.Current.GoToAsync(Sessao.RotaInicial);
        }
        catch (Exception)
        {
            MensagemErro = "Não foi possível conectar à sua conta Google. Verifique sua internet e tente novamente.";
        }
        finally
        {
            Carregando = false;
        }
    }
}
