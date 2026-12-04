using System.Globalization;
using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;
using Trans_logi.Models;

namespace Trans_logi.Data;

// Linha da tabela "movimentacoes" no Supabase (Postgres). As telas continuam usando
// MovimentacaoFinanceira (modelo de domínio); a conversão fica toda aqui.
// Datas viajam como texto "yyyy-MM-dd" (colunas "date") para nunca sofrerem
// deslocamento de fuso horário.
[Table("movimentacoes")]
public class MovimentacaoRow : BaseModel
{
    [PrimaryKey("id", true)]
    public Guid Id { get; set; }

    [Column("tipo")]
    public string Tipo { get; set; } = "despesa";                 // receita | despesa

    [Column("descricao")]
    public string Descricao { get; set; } = string.Empty;

    [Column("valor")]
    public decimal Valor { get; set; }

    [Column("categoria")]
    public string Categoria { get; set; } = string.Empty;

    [Column("forma_pagamento")]
    public string FormaPagamento { get; set; } = string.Empty;

    [Column("status")]
    public string Status { get; set; } = "pendente";              // pendente | pago

    [Column("data_vencimento")]
    public string? DataVencimento { get; set; }

    [Column("data_pagamento")]
    public string? DataPagamento { get; set; }

    [Column("comprovante_caminho")]
    public string? ComprovanteCaminho { get; set; }

    [Column("viagem_descricao")]
    public string? ViagemDescricao { get; set; }

    [Column("viagem_id")]
    public long? ViagemId { get; set; }

    [Column("litros")]
    public decimal? Litros { get; set; }

    [Column("divida_id")]
    public Guid? DividaId { get; set; }

    [Column("numero_parcela")]
    public int? NumeroParcela { get; set; }

    public static MovimentacaoRow From(MovimentacaoFinanceira m) => new()
    {
        Id = m.Id,
        Tipo = m.Tipo == TipoMovimentacao.Receita ? "receita" : "despesa",
        Descricao = m.Descricao,
        Valor = m.Valor,
        Categoria = m.Categoria,
        FormaPagamento = m.FormaPagamento,
        Status = m.Status == StatusTransacao.Pago ? "pago" : "pendente",
        DataVencimento = Texto(m.DataVencimento),
        DataPagamento = Texto(m.DataPagamento),
        ComprovanteCaminho = m.ComprovanteCaminho,
        ViagemDescricao = m.ViagemDescricao,
        ViagemId = m.ViagemId,
        Litros = m.Litros,
        DividaId = m.DividaId,
        NumeroParcela = m.NumeroParcela
    };

    public MovimentacaoFinanceira ToDomain() => new()
    {
        Id = Id,
        Tipo = Tipo == "receita" ? TipoMovimentacao.Receita : TipoMovimentacao.Despesa,
        Descricao = Descricao,
        Valor = Valor,
        Categoria = Categoria,
        FormaPagamento = FormaPagamento,
        Status = Status == "pago" ? StatusTransacao.Pago : StatusTransacao.Pendente,
        DataVencimento = Data(DataVencimento),
        DataPagamento = Data(DataPagamento),
        ComprovanteCaminho = ComprovanteCaminho,
        ViagemDescricao = ViagemDescricao,
        ViagemId = ViagemId,
        Litros = Litros,
        DividaId = DividaId,
        NumeroParcela = NumeroParcela
    };

    public static string? Texto(DateTime? data) =>
        data?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static DateTime? Data(string? texto) =>
        DateTime.TryParse(texto, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d.Date : null;
}
