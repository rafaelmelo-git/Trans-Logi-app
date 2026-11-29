using Trans_logi.Models;

namespace Trans_logi.Services.Equipe;

public interface IEquipeService
{
    // Id do usuário logado (para impedir que o admin tire o próprio acesso).
    Guid? MeuId { get; }

    // Todos os usuários (só o administrador consegue ler a lista inteira: política RLS do banco).
    Task<List<Usuario>> ListarAsync();

    // status: aguardando_aprovacao | ativo | inativo. perfil: administrador | gestor_frota | financeiro | operador.
    Task DefinirAcessoAsync(Guid usuarioId, string? perfil, string status);
}
