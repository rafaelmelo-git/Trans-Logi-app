namespace Trans_logi.Models;

// Os 4 perfis do sistema. "Codigo" é o texto gravado no banco; "Telas" explica ao administrador
// o que cada perfil enxerga (é o mesmo critério usado pela classe Sessao).
public record PerfilInfo(string Codigo, string Nome, string Telas);

public static class Perfis
{
    public static readonly IReadOnlyList<PerfilInfo> Todos = new List<PerfilInfo>
    {
        new("administrador", "Administrador",
            "Vê tudo: Início, Financeiro, Frota, Viagens e Equipe."),
        new("gestor_frota", "Gestor de Frota",
            "Início (indicadores de frota), Frota e Viagens. Não vê o caixa."),
        new("financeiro", "Financeiro",
            "Início (indicadores financeiros) e Financeiro. Não vê frota nem viagens."),
        new("operador", "Motorista/Operador",
            "Somente Viagens, para apontar o hodômetro.")
    };

    public static string Nome(string? codigo) =>
        Todos.FirstOrDefault(p => p.Codigo == codigo)?.Nome ?? "Sem perfil";
}
