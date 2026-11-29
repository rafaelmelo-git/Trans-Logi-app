using Trans_logi.Models;

namespace Trans_logi.Services.Equipe;

public class EquipeService : IEquipeService
{
    private readonly Supabase.Client _supabase;

    public EquipeService(Supabase.Client supabase)
    {
        _supabase = supabase;
    }

    public Guid? MeuId =>
        Guid.TryParse(_supabase.Auth.CurrentUser?.Id, out var id) ? id : null;

    public async Task<List<Usuario>> ListarAsync()
    {
        var resposta = await _supabase.From<Usuario>().Get();

        return resposta.Models
            .OrderBy(u => u.Status == "aguardando_aprovacao" ? 0 : u.Status == "ativo" ? 1 : 2)
            .ThenBy(u => u.Nome)
            .ToList();
    }

    // A regra de quem pode fazer isso mora no banco (função definir_acesso): mesmo que alguém
    // burle a tela, só administrador consegue alterar perfis (US18).
    public async Task DefinirAcessoAsync(Guid usuarioId, string? perfil, string status)
    {
        await _supabase.Rpc("definir_acesso", new Dictionary<string, object?>
        {
            ["p_id"] = usuarioId,
            ["p_perfil"] = perfil,
            ["p_status"] = status
        });
    }
}
