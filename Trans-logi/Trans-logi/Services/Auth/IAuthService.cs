using Trans_logi.Models;

namespace Trans_logi.Services.Auth;

public interface IAuthService
{
    Task<Usuario?> EntrarComGoogleAsync();

    // Busca de novo o cadastro do usuário logado (perfil e status atuais).
    Task<Usuario?> RecarregarUsuarioAsync();

    Usuario? UsuarioAtual { get; }

    Task SairAsync();
}
