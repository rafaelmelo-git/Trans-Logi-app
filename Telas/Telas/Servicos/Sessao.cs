namespace Telas.Servicos;

public enum Perfil
{
    Administrador,
    GestorFrota,
    Financeiro,
    Operador
}

// Guarda quem está logado. Por enquanto o login é provisório e entra como Administrador.
// Quando o backend existir, o perfil virá do servidor após o login com Google.
public static class Sessao
{
    public static Perfil PerfilAtual { get; set; } = Perfil.Administrador;

    public static string PerfilTexto => PerfilAtual switch
    {
        Perfil.Administrador => "Administrador",
        Perfil.GestorFrota => "Gestor de Frota",
        Perfil.Financeiro => "Financeiro",
        _ => "Motorista/Operador"
    };

    public static bool PodeVerFinanceiro =>
        PerfilAtual == Perfil.Administrador || PerfilAtual == Perfil.Financeiro;

    public static bool PodeVerFrota =>
        PerfilAtual == Perfil.Administrador || PerfilAtual == Perfil.GestorFrota;

    public static bool PodeAcessar(string aba) => aba switch
    {
        "Home" => PerfilAtual != Perfil.Operador,
        "Financeiro" => PodeVerFinanceiro,
        "Frota" => PodeVerFrota,
        "Viagens" => PerfilAtual != Perfil.Financeiro,
        "Equipe" => PerfilAtual == Perfil.Administrador,
        _ => false
    };
}
