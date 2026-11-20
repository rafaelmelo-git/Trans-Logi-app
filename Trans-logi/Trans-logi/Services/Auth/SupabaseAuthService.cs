using Supabase;
using Supabase.Gotrue;
using Trans_logi.Models;

namespace Trans_logi.Services.Auth;

public class SupabaseAuthService : IAuthService
{
	private readonly Supabase.Client _supabase;

	private const string CallbackScheme = "trans-logi";

	public Usuario? UsuarioAtual { get; private set; }

	public SupabaseAuthService(Supabase.Client supabase)
    {
        _supabase = supabase;
    }

	public async Task<Usuario?> EntrarComGoogleAsync()
	{
		var signInUrl = await _supabase.Auth.SignIn(Supabase.Gotrue.Constants.Provider.Google, new SignInOptions
        {
            RedirectTo = "translogi://auth-callback"
        });

        var resultado = await WebAuthenticator.Default.AuthenticateAsync(new WebAuthenticatorOptions
        {
            Url = new Uri(signInUrl.Uri!.ToString()),
            CallbackUrl = new Uri("translogi://auth-callback")
        });

        var fragmento = string.Join("&",
            resultado.Properties.Select(p => $"{p.Key}={Uri.EscapeDataString(p.Value)}"));

        var callbackUri = new Uri($"{CallbackScheme}://auth-callback#{fragmento}");

        var session = await _supabase.Auth.GetSessionFromUrl(callbackUri);
        if (session?.User is null)
            return null;

        var usuario = await _supabase
            .From<Usuario>()
            .Where(u => u.Id == Guid.Parse(session.User.Id))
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