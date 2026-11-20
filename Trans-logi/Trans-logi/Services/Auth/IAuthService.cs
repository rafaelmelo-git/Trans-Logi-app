using Trans_logi.Models;

namespace Trans_logi.Services.Auth;

public interface IAuthService
{
    Task<Usuario?> EntrarComGoogleAsync();

    Usuario? UsuarioAtual { get; }

    Task SairAsync();
}