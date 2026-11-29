using Supabase.Gotrue;
using Trans_logi.Models;

namespace Trans_logi.Services.Auth;

public class SupabaseAuthService : IAuthService
{
    private readonly Supabase.Client _supabase;

    // Precisa ser igual ao DataScheme da WebAuthenticationCallbackActivity (minúsculas)
    private const string CallbackScheme = "translogi";

    public Usuario? UsuarioAtual { get; private set; }

    public SupabaseAuthService(Supabase.Client supabase)
    {
        _supabase = supabase;
    }

    public async Task<Usuario?> EntrarComGoogleAsync()
    {
        // 1. Pede ao Supabase a URL de login do Google
        var signInUrl = await _supabase.Auth.SignIn(
            Supabase.Gotrue.Constants.Provider.Google,
            new SignInOptions { RedirectTo = $"{CallbackScheme}://auth-callback" });

        // 2. Abre o navegador do sistema e espera o retorno pelo deep link
        var resultado = await WebAuthenticator.Default.AuthenticateAsync(
            new WebAuthenticatorOptions
            {
                Url = new Uri(signInUrl.Uri!.ToString()),
                CallbackUrl = new Uri($"{CallbackScheme}://auth-callback")
            });

        // 3. Repassa TUDO que o Supabase devolveu (access_token, refresh_token, expires_in, token_type...)
        var fragmento = string.Join("&",
            resultado.Properties.Select(p => $"{p.Key}={Uri.EscapeDataString(p.Value)}"));

        var callbackUri = new Uri($"{CallbackScheme}://auth-callback#{fragmento}");

        var session = await _supabase.Auth.GetSessionFromUrl(callbackUri);
        if (session?.User is null)
            return null;

        // 4. Busca o registro do usuário (perfil e status de aprovação)
        var usuario = await _supabase
            .From<Usuario>()
            .Where(u => u.Id == Guid.Parse(session.User.Id!))
            .Single();

        UsuarioAtual = usuario;
        return usuario;
    }

    public async Task<Usuario?> RecarregarUsuarioAsync()
    {
        if (!Guid.TryParse(_supabase.Auth.CurrentUser?.Id, out var id))
            return null;

        var usuario = await _supabase
            .From<Usuario>()
            .Where(u => u.Id == id)
            .Single();

        UsuarioAtual = usuario;
        return usuario;
    }

    public async Task SairAsync()
    {
        await _supabase.Auth.SignOut();
        UsuarioAtual = null;
    }
}
