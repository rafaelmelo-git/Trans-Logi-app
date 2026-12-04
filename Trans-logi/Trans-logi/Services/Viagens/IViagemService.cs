using Trans_logi.Models;

namespace Trans_logi.Services.Viagens;

public interface IViagemService
{
    // Viagens que o usuário logado pode ver (o Operador só vê as dele: regra do banco).
    Task<List<Viagem>> ListarAsync();

    Task<List<Rota>> ListarRotasAsync();

    Task<Rota> CadastrarRotaAsync(Rota rota);

    Task<List<Motorista>> ListarMotoristasAsync();

    // US10: resultado por viagem. Vem vazio para perfis sem acesso (ex.: Operador).
    Task<List<ResumoViagem>> ListarResumosAsync();

    // US08: abre a viagem e marca o veículo como "em viagem" na MESMA transação.
    Task AbrirAsync(long veiculoId, long motoristaId, long rotaId, decimal kmInicial);

    // US08: fecha a viagem, grava os km rodados e devolve o veículo para "disponível".
    Task FecharAsync(long viagemId, decimal kmFinal);

    // Usado pelo Financeiro (US09): viagens recentes para vincular um lançamento.
    Task<List<ViagemOpcao>> ListarOpcoesAsync();
}
