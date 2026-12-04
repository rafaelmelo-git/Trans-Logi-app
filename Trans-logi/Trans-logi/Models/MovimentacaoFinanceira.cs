using System.ComponentModel.DataAnnotations;

namespace Trans_logi.Models;

public class MovimentacaoFinanceira
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public TipoMovimentacao Tipo { get; set; } = TipoMovimentacao.Despesa;

    [Required]
    [MaxLength(200)]
    public string Descricao { get; set; } = string.Empty;

    public decimal Valor { get; set; }

    [Required]
    [MaxLength(100)]
    public string Categoria { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string FormaPagamento { get; set; } = string.Empty;

    [Required]
    public StatusTransacao Status { get; set; } = StatusTransacao.Pendente;

    public DateTime? DataVencimento { get; set; }

    public DateTime? DataPagamento { get; set; }

    [MaxLength(500)]
    public string? ComprovanteCaminho { get; set; }

    [MaxLength(200)]
    public string? ViagemDescricao { get; set; }

    // Vínculo real com a viagem (US09). ViagemDescricao guarda só o texto mostrado na lista.
    public long? ViagemId { get; set; }

    // Litros abastecidos (só faz sentido na categoria Combustível). Alimenta o consumo km/l (US10).
    public decimal? Litros { get; set; }

    public Guid? DividaId { get; set; }

    public int? NumeroParcela { get; set; }

    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;
}
