using Telas.Modelos;

namespace Telas.Servicos;

public interface IFinanceiroService
{
    Task InicializarBancoAsync();

    Task<MovimentacaoFinanceira> RegistrarMovimentacaoAsync(MovimentacaoFinanceira mov);

    Task<DividaFinanciamento> RegistrarDividaComParcelasAsync(DividaFinanciamento divida);

    Task<decimal> ObterSaldoAtualAsync();

    Task<ResumoFinanceiro> ObterResumoAsync();

    Task<List<ProjecaoMensal>> ObterProjecaoFuturaAsync(int quantidadeMeses = 6);

    Task<List<MovimentacaoFinanceira>> ListarMovimentacoesAsync(StatusTransacao? filtroStatus = null);

    Task<MovimentacaoFinanceira> LiquidarMovimentacaoAsync(Guid movimentacaoId, DateTime dataPagamento);

    Task ExcluirMovimentacaoAsync(Guid movimentacaoId);

    Task<string> SalvarComprovanteAsync(FileResult arquivo);
}
