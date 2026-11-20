namespace Trans_logi.Services.Auth;

public enum Perfil
{
    Administrador,
    GestorFrota,
    Financeiro,
    Operador
}

// Guarda quem está logado. O perfil vem da tabela "Equipes" do Supabase depois do login com Google.
// O padrão é o MENOR privilégio (Operador): se algo falhar, ninguém ganha acesso a mais por engano.
// Importante: isto só controla o que aparece na tela. A proteção de verdade (US18) são as
// políticas RLS no banco (veja sql/schema_financeiro.sql).
public static class Sessao
{
    public static Perfil PerfilAtual { get; private set; } = Perfil.Operador;

    // Chamado pelo LoginViewModel logo depois do login. Texto vem do banco: administrador | gestor_frota | financeiro | operador
    public static void Iniciar(string? perfilDoBanco)
    {
        PerfilAtual = perfilDoBanco switch
        {
            "administrador" => Perfil.Administrador,
            "gestor_frota" => Perfil.GestorFrota,
            "financeiro" => Perfil.Financeiro,
            _ => Perfil.Operador
        };
    }

    public static void Encerrar() => PerfilAtual = Perfil.Operador;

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

    // Primeira tela de cada perfil (US17): o Operador abre direto em Viagens.
    public static string RotaInicial => PerfilAtual == Perfil.Operador ? "//ViagensPage" : "//HomePage";

    // Usado no início de cada tela: se o perfil não pode ver a aba, volta para a tela inicial dele.
    public static async Task<bool> GarantirAcessoAsync(string aba)
    {
        if (PodeAcessar(aba))
            return true;

        await Shell.Current.GoToAsync(RotaInicial);
        return false;
    }
}
