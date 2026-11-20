using System.Globalization;
using Trans_logi.Data;
using Trans_logi.Models;

namespace Trans_logi.Services.Financeiro;

// Mesma regra de negócio que existia com SQLite local, agora lendo/gravando no Postgres do Supabase.
// Quem protege os dados de verdade é o banco (RLS): só Administrador e Financeiro enxergam estas tabelas.
public class FinanceiroService : IFinanceiroService
{
    private readonly Supabase.Client _supabase;

    public FinanceiroService(Supabase.Client supabase)
    {
        _supabase = supabase;
    }

    public async Task<MovimentacaoFinanceira> RegistrarMovimentacaoAsync(MovimentacaoFinanceira mov)
    {
        ValidarMovimentacao(mov);

        var resposta = await _supabase.From<MovimentacaoRow>().Insert(MovimentacaoRow.From(mov));
        var salvo = resposta.Models.FirstOrDefault();

        return salvo?.ToDomain() ?? mov;
    }

    public async Task<DividaFinanciamento> RegistrarDividaComParcelasAsync(DividaFinanciamento divida)
    {
        if (divida.QuantidadeParcelas <= 0)
            throw new ArgumentException("A quantidade de parcelas deve ser maior que zero.", nameof(divida.QuantidadeParcelas));

        if (divida.ValorParcela <= 0)
            throw new ArgumentException("O valor da parcela deve ser maior que zero.", nameof(divida.ValorParcela));

        if (string.IsNullOrWhiteSpace(divida.Descricao))
            throw new ArgumentException("A descrição do financiamento é obrigatória.", nameof(divida.Descricao));

        // A função SQL "registrar_divida_com_parcelas" insere a dívida e as N parcelas na MESMA
        // transação: se qualquer parcela falhar, o Postgres desfaz tudo (rollback automático).
        await _supabase.Rpc("registrar_divida_com_parcelas", new Dictionary<string, object?>
        {
            ["p_id"] = divida.Id,
            ["p_descricao"] = divida.Descricao,
            ["p_quantidade"] = divida.QuantidadeParcelas,
            ["p_valor_parcela"] = divida.ValorParcela,
            ["p_primeiro_vencimento"] = MovimentacaoRow.Texto(divida.DataPrimeiroVencimento),
            ["p_quitacao"] = divida.ValorQuitacaoAntecipada
        });

        return divida;
    }

    public async Task<decimal> ObterSaldoAtualAsync()
    {
        var todas = await CarregarTodasAsync();
        return SaldoRealizado(todas);
    }

    public async Task<ResumoFinanceiro> ObterResumoAsync()
    {
        var todas = await CarregarTodasAsync();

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
            saldoPrevisto);
    }

    public async Task<List<ProjecaoMensal>> ObterProjecaoFuturaAsync(int quantidadeMeses = 6)
    {
        var todas = await CarregarTodasAsync();
        var saldoAcumulado = SaldoRealizado(todas);

        var pendentes = todas
            .Where(m => m.Status == StatusTransacao.Pendente && m.DataVencimento != null)
            .ToList();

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
                saldoAcumulado));
        }

        return projecoes;
    }

    public async Task<List<MovimentacaoFinanceira>> ListarMovimentacoesAsync(StatusTransacao? filtroStatus = null)
    {
        var todas = await CarregarTodasAsync();

        if (filtroStatus.HasValue)
            todas = todas.Where(m => m.Status == filtroStatus.Value).ToList();

        return todas
            .OrderByDescending(m => m.DataPagamento ?? m.DataVencimento ?? DateTime.MinValue)
            .ToList();
    }

    public async Task<MovimentacaoFinanceira> LiquidarMovimentacaoAsync(Guid movimentacaoId, DateTime dataPagamento)
    {
        var resposta = await _supabase.From<MovimentacaoRow>()
            .Where(x => x.Id == movimentacaoId)
            .Set(x => x.Status, "pago")
            .Set(x => x.DataPagamento!, MovimentacaoRow.Texto(dataPagamento)!)
            .Update();

        var atualizado = resposta.Models.FirstOrDefault()
            ?? throw new KeyNotFoundException($"Movimentação {movimentacaoId} não encontrada (ou sem permissão).");

        return atualizado.ToDomain();
    }

    public async Task ExcluirMovimentacaoAsync(Guid movimentacaoId)
    {
        await _supabase.From<MovimentacaoRow>()
            .Where(x => x.Id == movimentacaoId)
            .Delete();
    }

    // O comprovante continua salvo no aparelho. Próximo passo natural: Supabase Storage.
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

    // Atenção: o Supabase devolve no máximo 1000 linhas por consulta. Para volumes maiores,
    // mova estes somatórios para uma view/função SQL (veja o INTEGRACAO.md, "Próximos passos").
    private async Task<List<MovimentacaoFinanceira>> CarregarTodasAsync()
    {
        var resposta = await _supabase.From<MovimentacaoRow>().Get();
        return resposta.Models.Select(r => r.ToDomain()).ToList();
    }

    private static decimal SaldoRealizado(List<MovimentacaoFinanceira> todas)
    {
        var pagas = todas.Where(m => m.Status == StatusTransacao.Pago).ToList();
        var receitas = pagas.Where(m => m.Tipo == TipoMovimentacao.Receita).Sum(m => m.Valor);
        var despesas = pagas.Where(m => m.Tipo == TipoMovimentacao.Despesa).Sum(m => m.Valor);
        return receitas - despesas;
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
