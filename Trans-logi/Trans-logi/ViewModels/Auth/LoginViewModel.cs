using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Trans_logi.Services.Auth;

namespace Trans_logi.ViewModels.Auth;

public partial class LoginViewModel : ObservableObject
{
    private readonly IAuthService _authService;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NaoCarregando))]
    private bool carregando;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemMensagemErro))]
    private string? mensagemErro;

    public bool NaoCarregando => !Carregando;
    public bool TemMensagemErro => !string.IsNullOrEmpty(MensagemErro);

    public LoginViewModel(IAuthService authService)
    {
        _authService = authService;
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

            // US16: usuário novo entra sempre como "aguardando_aprovacao"
            if (usuario.Status == "aguardando_aprovacao")
            {
                Sessao.Encerrar();
                await Shell.Current.GoToAsync("//PendingApprovalPage");
                return;
            }

            // Guarda o perfil vindo do banco: é ele que decide quais abas e blocos aparecem.
            Sessao.Iniciar(usuario.Perfil);

            // US17: o Operador abre direto em Viagens; os demais perfis, na Home.
            await Shell.Current.GoToAsync(Sessao.RotaInicial);
        }
        catch (Exception ex)
        {
            MensagemErro = "Não foi possível conectar à sua conta Google. Verifique sua internet e tente novamente.";
        }
        finally
        {
            Carregando = false;
        }
    }
}
