using Trans_logi.Models;

namespace Trans_logi.Services.Financeiro;

public interface IFinanceiroService
{
    Task<MovimentacaoFinanceira> RegistrarMovimentacaoAsync(MovimentacaoFinanceira mov);

    // US04: grava a dívida e TODAS as parcelas numa única transação do banco (tudo ou nada).
    Task<DividaFinanciamento> RegistrarDividaComParcelasAsync(DividaFinanciamento divida);

    Task<decimal> ObterSaldoAtualAsync();

    Task<ResumoFinanceiro> ObterResumoAsync();

    Task<List<ProjecaoMensal>> ObterProjecaoFuturaAsync(int quantidadeMeses = 6);

    Task<List<MovimentacaoFinanceira>> ListarMovimentacoesAsync(StatusTransacao? filtroStatus = null);

    Task<MovimentacaoFinanceira> LiquidarMovimentacaoAsync(Guid movimentacaoId, DateTime dataPagamento);

    Task ExcluirMovimentacaoAsync(Guid movimentacaoId);

    Task<string> SalvarComprovanteAsync(FileResult arquivo);
}
