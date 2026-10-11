using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Telas.Dados;
using Telas.Modelos;

namespace Telas.Servicos;

public class FinanceiroService : IFinanceiroService
{
    private readonly PlaceholderDbContext _context;

    public FinanceiroService(PlaceholderDbContext context)
    {
        _context = context;
    }

    public async Task InicializarBancoAsync()
    {
        await _context.Database.EnsureCreatedAsync();
    }

    public async Task<MovimentacaoFinanceira> RegistrarMovimentacaoAsync(MovimentacaoFinanceira mov)
    {
        ValidarMovimentacao(mov);

        _context.Movimentacoes.Add(mov);
        await _context.SaveChangesAsync();

        return mov;
    }

    public async Task<DividaFinanciamento> RegistrarDividaComParcelasAsync(DividaFinanciamento divida)
    {
        if (divida.QuantidadeParcelas <= 0)
            throw new ArgumentException("A quantidade de parcelas deve ser maior que zero.", nameof(divida.QuantidadeParcelas));

        if (divida.ValorParcela <= 0)
            throw new ArgumentException("O valor da parcela deve ser maior que zero.", nameof(divida.ValorParcela));

        if (string.IsNullOrWhiteSpace(divida.Descricao))
            throw new ArgumentException("A descrição do financiamento é obrigatória.", nameof(divida.Descricao));

        // Controle transacional com Rollback para garantir atomicidade total
        await using var transacao = await _context.Database.BeginTransactionAsync();

        try
        {
            _context.Dividas.Add(divida);
            await _context.SaveChangesAsync();

            // Gera automaticamente N parcelas pendentes incrementando os meses
            for (int i = 1; i <= divida.QuantidadeParcelas; i++)
            {
                var dataVencimento = divida.DataPrimeiroVencimento.AddMonths(i - 1);

                var parcela = new MovimentacaoFinanceira
                {
                    Tipo = TipoMovimentacao.Despesa,
                    Descricao = $"{divida.Descricao} ({i}/{divida.QuantidadeParcelas})",
                    Valor = divida.ValorParcela,
                    Categoria = "Financiamento",
                    FormaPagamento = "Boleto",
                    Status = StatusTransacao.Pendente,
                    DataVencimento = dataVencimento,
                    DividaId = divida.Id,
                    NumeroParcela = i,
                    CriadoEm = DateTime.UtcNow
                };

                _context.Movimentacoes.Add(parcela);
            }

            await _context.SaveChangesAsync();
            await transacao.CommitAsync();

            return divida;
        }
        catch
        {
            await transacao.RollbackAsync();
            throw;
        }
    }

    public async Task<decimal> ObterSaldoAtualAsync()
    {
        var pagas = await _context.Movimentacoes
            .AsNoTracking()
            .Where(m => m.Status == StatusTransacao.Pago)
            .ToListAsync();

        var receitasPagas = pagas.Where(m => m.Tipo == TipoMovimentacao.Receita).Sum(m => m.Valor);
        var despesasPagas = pagas.Where(m => m.Tipo == TipoMovimentacao.Despesa).Sum(m => m.Valor);

        return receitasPagas - despesasPagas;
    }

    public async Task<ResumoFinanceiro> ObterResumoAsync()
    {
        var todas = await _context.Movimentacoes
            .AsNoTracking()
            .ToListAsync();

        var receitasPagas = todas
            .Where(m => m.Status == StatusTransacao.Pago && m.Tipo == TipoMovimentacao.Receita)
            .Sum(m => m.Valor);

        var despesasPagas = todas
            .Where(m => m.Status == StatusTransacao.Pago && m.Tipo == TipoMovimentacao.Despesa)
            .Sum(m => m.Valor);

        var pendentesReceber = todas
            .Where(m => m.Status == StatusTransacao.Pendente && m.Tipo == TipoMovimentacao.Receita)
            .Sum(m => m.Valor);

        var pendentesPagar = todas
            .Where(m => m.Status == StatusTransacao.Pendente && m.Tipo == TipoMovimentacao.Despesa)
            .Sum(m => m.Valor);

        var saldoAtual = receitasPagas - despesasPagas;
        var saldoPrevisto = saldoAtual + pendentesReceber - pendentesPagar;

        return new ResumoFinanceiro(
            saldoAtual,
            receitasPagas,
            despesasPagas,
            pendentesReceber,
            pendentesPagar,
            saldoPrevisto
        );
    }

    public async Task<List<ProjecaoMensal>> ObterProjecaoFuturaAsync(int quantidadeMeses = 6)
    {
        var saldoAcumulado = await ObterSaldoAtualAsync();

        var pendentes = await _context.Movimentacoes
            .AsNoTracking()
            .Where(m => m.Status == StatusTransacao.Pendente && m.DataVencimento != null)
            .ToListAsync();

        var projecoes = new List<ProjecaoMensal>();
        var culturaPtBr = new CultureInfo("pt-BR");
        var dataBase = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

        for (int i = 0; i < quantidadeMeses; i++)
        {
            var mesRef = dataBase.AddMonths(i);
            var ano = mesRef.Year;
            var mes = mesRef.Month;
            var nomeMes = culturaPtBr.DateTimeFormat.GetMonthName(mes);
            nomeMes = char.ToUpper(nomeMes[0]) + nomeMes[1..];

            var movsDoMes = pendentes
                .Where(m => m.DataVencimento!.Value.Year == ano && m.DataVencimento.Value.Month == mes)
                .ToList();

            var entradasPrevistas = movsDoMes
                .Where(m => m.Tipo == TipoMovimentacao.Receita)
                .Sum(m => m.Valor);

            var saidasPrevistas = movsDoMes
                .Where(m => m.Tipo == TipoMovimentacao.Despesa)
                .Sum(m => m.Valor);

            var saldoMesPrevisto = entradasPrevistas - saidasPrevistas;
            saldoAcumulado += saldoMesPrevisto;

            projecoes.Add(new ProjecaoMensal(
                ano,
                mes,
                $"{nomeMes}/{ano}",
                entradasPrevistas,
                saidasPrevistas,
                saldoMesPrevisto,
                saldoAcumulado
            ));
        }

        return projecoes;
    }

    public async Task<List<MovimentacaoFinanceira>> ListarMovimentacoesAsync(StatusTransacao? filtroStatus = null)
    {
        var query = _context.Movimentacoes.AsNoTracking().AsQueryable();

        if (filtroStatus.HasValue)
        {
            query = query.Where(m => m.Status == filtroStatus.Value);
        }

        return await query
            .OrderByDescending(m => m.DataPagamento ?? m.DataVencimento ?? m.CriadoEm)
            .ToListAsync();
    }

    public async Task<MovimentacaoFinanceira> LiquidarMovimentacaoAsync(Guid movimentacaoId, DateTime dataPagamento)
    {
        var mov = await _context.Movimentacoes.FindAsync(movimentacaoId)
            ?? throw new KeyNotFoundException($"Movimentação {movimentacaoId} não encontrada.");

        mov.Status = StatusTransacao.Pago;
        mov.DataPagamento = dataPagamento;

        await _context.SaveChangesAsync();
        return mov;
    }

    public async Task ExcluirMovimentacaoAsync(Guid movimentacaoId)
    {
        var mov = await _context.Movimentacoes.FindAsync(movimentacaoId);
        if (mov != null)
        {
            _context.Movimentacoes.Remove(mov);
            await _context.SaveChangesAsync();
        }
    }

    public async Task<string> SalvarComprovanteAsync(FileResult arquivo)
    {
        var pastaComprovantes = Path.Combine(FileSystem.AppDataDirectory, "comprovantes");
        if (!Directory.Exists(pastaComprovantes))
            Directory.CreateDirectory(pastaComprovantes);

        var extensao = Path.GetExtension(arquivo.FileName);
        if (string.IsNullOrWhiteSpace(extensao))
            extensao = ".jpg";

        var nomeArquivo = $"{Guid.NewGuid()}{extensao}";
        var caminhoDestino = Path.Combine(pastaComprovantes, nomeArquivo);

        await using var streamOrigem = await arquivo.OpenReadAsync();
        await using var streamDestino = File.Create(caminhoDestino);
        await streamOrigem.CopyToAsync(streamDestino);

        return caminhoDestino;
    }

    private static void ValidarMovimentacao(MovimentacaoFinanceira mov)
    {
        if (mov.Valor <= 0)
            throw new ArgumentException("O valor da movimentação deve ser maior que zero.", nameof(mov.Valor));

        if (string.IsNullOrWhiteSpace(mov.Descricao))
            throw new ArgumentException("A descrição é obrigatória.", nameof(mov.Descricao));

        if (string.IsNullOrWhiteSpace(mov.Categoria))
            throw new ArgumentException("A categoria é obrigatória.", nameof(mov.Categoria));

        if (string.IsNullOrWhiteSpace(mov.FormaPagamento))
            throw new ArgumentException("A forma de pagamento é obrigatória.", nameof(mov.FormaPagamento));

        if (mov.Status == StatusTransacao.Pago && !mov.DataPagamento.HasValue)
            throw new InvalidOperationException("Para movimentações com status 'Pago', a data de pagamento deve ser informada.");

        if (mov.Status == StatusTransacao.Pendente && !mov.DataVencimento.HasValue)
            mov.DataVencimento = DateTime.Today;
    }
}
