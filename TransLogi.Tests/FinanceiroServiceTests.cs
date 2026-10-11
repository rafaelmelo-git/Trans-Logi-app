using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Telas.Dados;
using Telas.Modelos;
using Telas.Servicos;
using Xunit;

namespace TransLogi.Tests;

public class FinanceiroServiceTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly PlaceholderDbContext _context;
    private readonly FinanceiroService _service;

    public FinanceiroServiceTests()
    {
        // Cria banco SQLite em memória isolado para os testes
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<PlaceholderDbContext>()
            .UseSqlite(_connection)
            .Options;

        _context = new PlaceholderDbContext(options);
        _context.Database.EnsureCreated();

        _service = new FinanceiroService(_context);
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    [Fact]
    public async Task RegistrarMovimentacao_ComDadosValidos_SalvaComSucesso()
    {
        var mov = new MovimentacaoFinanceira
        {
            Tipo = TipoMovimentacao.Receita,
            Descricao = "Frete Belo Horizonte para São Paulo",
            Valor = 4200.00m,
            Categoria = "Frete",
            FormaPagamento = "Pix",
            Status = StatusTransacao.Pago,
            DataPagamento = DateTime.Today
        };

        var salvo = await _service.RegistrarMovimentacaoAsync(mov);

        Assert.NotNull(salvo);
        Assert.NotEqual(Guid.Empty, salvo.Id);

        var noBanco = await _context.Movimentacoes.FindAsync(salvo.Id);
        Assert.NotNull(noBanco);
        Assert.Equal(4200.00m, noBanco.Valor);
        Assert.Equal(StatusTransacao.Pago, noBanco.Status);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-100)]
    public async Task RegistrarMovimentacao_ValorInvalido_LancaExcecao(decimal valorInvalido)
    {
        var mov = new MovimentacaoFinanceira
        {
            Tipo = TipoMovimentacao.Despesa,
            Descricao = "Abastecimento",
            Valor = valorInvalido,
            Categoria = "Combustível",
            FormaPagamento = "Cartão",
            Status = StatusTransacao.Pendente
        };

        await Assert.ThrowsAsync<ArgumentException>(() => _service.RegistrarMovimentacaoAsync(mov));
    }

    [Fact]
    public async Task RegistrarMovimentacao_StatusPago_SemDataPagamento_LancaExcecao()
    {
        var mov = new MovimentacaoFinanceira
        {
            Tipo = TipoMovimentacao.Receita,
            Descricao = "Frete",
            Valor = 1000m,
            Categoria = "Frete",
            FormaPagamento = "Pix",
            Status = StatusTransacao.Pago,
            DataPagamento = null
        };

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.RegistrarMovimentacaoAsync(mov));
    }

    [Fact]
    public async Task ObterSaldoAtual_ConsideraEstritamenteMovimentacoesPagas()
    {
        // 1. Receita Paga: R$ 5.000,00
        await _service.RegistrarMovimentacaoAsync(new MovimentacaoFinanceira
        {
            Tipo = TipoMovimentacao.Receita,
            Descricao = "Frete A",
            Valor = 5000m,
            Categoria = "Frete",
            FormaPagamento = "Pix",
            Status = StatusTransacao.Pago,
            DataPagamento = DateTime.Today
        });

        // 2. Despesa Paga: R$ 1.500,00
        await _service.RegistrarMovimentacaoAsync(new MovimentacaoFinanceira
        {
            Tipo = TipoMovimentacao.Despesa,
            Descricao = "Diesel A",
            Valor = 1500m,
            Categoria = "Combustível",
            FormaPagamento = "Cartão",
            Status = StatusTransacao.Pago,
            DataPagamento = DateTime.Today
        });

        // 3. Receita Pendente: R$ 3.000,00 (NÃO deve afetar saldo atual)
        await _service.RegistrarMovimentacaoAsync(new MovimentacaoFinanceira
        {
            Tipo = TipoMovimentacao.Receita,
            Descricao = "Frete B (Pendente)",
            Valor = 3000m,
            Categoria = "Frete",
            FormaPagamento = "Boleto",
            Status = StatusTransacao.Pendente,
            DataVencimento = DateTime.Today.AddDays(10)
        });

        // 4. Despesa Pendente: R$ 800,00 (NÃO deve afetar saldo atual)
        await _service.RegistrarMovimentacaoAsync(new MovimentacaoFinanceira
        {
            Tipo = TipoMovimentacao.Despesa,
            Descricao = "Manutenção (Pendente)",
            Valor = 800m,
            Categoria = "Manutenção",
            FormaPagamento = "Boleto",
            Status = StatusTransacao.Pendente,
            DataVencimento = DateTime.Today.AddDays(15)
        });

        var saldoAtual = await _service.ObterSaldoAtualAsync();
        Assert.Equal(3500m, saldoAtual); // 5000 - 1500 = 3500

        var resumo = await _service.ObterResumoAsync();
        Assert.Equal(3500m, resumo.SaldoAtualRealizado);
        Assert.Equal(5000m, resumo.TotalReceitasPagas);
        Assert.Equal(1500m, resumo.TotalDespesasPagas);
        Assert.Equal(3000m, resumo.TotalPendenteReceber);
        Assert.Equal(800m, resumo.TotalPendentePagar);
        Assert.Equal(5700m, resumo.SaldoPrevisto); // 3500 + 3000 - 800 = 5700
    }

    [Fact]
    public async Task RegistrarDividaComParcelas_GeraNParcelasMensaisAutomaticamente()
    {
        var dataInicial = new DateTime(2026, 11, 15);
        var divida = new DividaFinanciamento
        {
            Descricao = "Financiamento Caminhão Volvo",
            QuantidadeParcelas = 6,
            ValorParcela = 2500m,
            ValorQuitacaoAntecipada = 14000m,
            DataPrimeiroVencimento = dataInicial
        };

        var resultado = await _service.RegistrarDividaComParcelasAsync(divida);

        Assert.NotNull(resultado);
        Assert.Equal(15000m, resultado.ValorTotal);

        var parcelas = await _context.Movimentacoes
            .Where(m => m.DividaId == resultado.Id)
            .OrderBy(m => m.NumeroParcela)
            .ToListAsync();

        Assert.Equal(6, parcelas.Count);

        for (int i = 0; i < 6; i++)
        {
            var p = parcelas[i];
            Assert.Equal(i + 1, p.NumeroParcela);
            Assert.Equal(2500m, p.Valor);
            Assert.Equal(TipoMovimentacao.Despesa, p.Tipo);
            Assert.Equal(StatusTransacao.Pendente, p.Status);
            Assert.Equal(dataInicial.AddMonths(i), p.DataVencimento);
            Assert.Equal($"Financiamento Caminhão Volvo ({i + 1}/6)", p.Descricao);
        }
    }

    [Fact]
    public async Task RegistrarDividaComParcelas_ProtegidoPorRollback_SeFalharNaoSalvaNada()
    {
        var divida = new DividaFinanciamento
        {
            Descricao = "", // Inválido: descrição em branco causa exceção na validação
            QuantidadeParcelas = 5,
            ValorParcela = 1000m,
            DataPrimeiroVencimento = DateTime.Today
        };

        await Assert.ThrowsAsync<ArgumentException>(() => _service.RegistrarDividaComParcelasAsync(divida));

        var totalDividas = await _context.Dividas.CountAsync();
        var totalMovs = await _context.Movimentacoes.CountAsync();

        Assert.Equal(0, totalDividas);
        Assert.Equal(0, totalMovs);
    }

    [Fact]
    public async Task LiquidarMovimentacao_AtualizaStatusEDataDePagamento()
    {
        var mov = await _service.RegistrarMovimentacaoAsync(new MovimentacaoFinanceira
        {
            Tipo = TipoMovimentacao.Despesa,
            Descricao = "Conta de Luz Garagem",
            Valor = 350m,
            Categoria = "Geral",
            FormaPagamento = "Boleto",
            Status = StatusTransacao.Pendente,
            DataVencimento = DateTime.Today
        });

        var dataPag = DateTime.Today;
        var liquidada = await _service.LiquidarMovimentacaoAsync(mov.Id, dataPag);

        Assert.Equal(StatusTransacao.Pago, liquidada.Status);
        Assert.Equal(dataPag, liquidada.DataPagamento);

        var noBanco = await _context.Movimentacoes.FindAsync(mov.Id);
        Assert.NotNull(noBanco);
        Assert.Equal(StatusTransacao.Pago, noBanco.Status);
    }

    [Fact]
    public async Task ObterProjecaoFutura_AgrupaPendentesPorMesDeVencimento()
    {
        var baseDate = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

        // Mês 1: Receita pendente 2000
        await _service.RegistrarMovimentacaoAsync(new MovimentacaoFinanceira
        {
            Tipo = TipoMovimentacao.Receita,
            Descricao = "Frete Futuro Mês 1",
            Valor = 2000m,
            Categoria = "Frete",
            FormaPagamento = "Pix",
            Status = StatusTransacao.Pendente,
            DataVencimento = baseDate.AddDays(5)
        });

        // Mês 2: Despesa pendente 800
        await _service.RegistrarMovimentacaoAsync(new MovimentacaoFinanceira
        {
            Tipo = TipoMovimentacao.Despesa,
            Descricao = "Parcela Futura Mês 2",
            Valor = 800m,
            Categoria = "Financiamento",
            FormaPagamento = "Boleto",
            Status = StatusTransacao.Pendente,
            DataVencimento = baseDate.AddMonths(1).AddDays(5)
        });

        var projecoes = await _service.ObterProjecaoFuturaAsync(3);

        Assert.Equal(3, projecoes.Count);
        Assert.Equal(2000m, projecoes[0].EntradasPrevistas);
        Assert.Equal(0m, projecoes[0].SaidasPrevistas);
        Assert.Equal(2000m, projecoes[0].SaldoMesPrevisto);

        Assert.Equal(0m, projecoes[1].EntradasPrevistas);
        Assert.Equal(800m, projecoes[1].SaidasPrevistas);
        Assert.Equal(-800m, projecoes[1].SaldoMesPrevisto);
    }
}
