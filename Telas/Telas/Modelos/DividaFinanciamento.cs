using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Telas.Modelos;

[Table("Dividas")]
public class DividaFinanciamento
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    [MaxLength(200)]
    public string Descricao { get; set; } = string.Empty;

    public int QuantidadeParcelas { get; set; }

    public decimal ValorParcela { get; set; }

    public decimal ValorTotal => QuantidadeParcelas * ValorParcela;

    public decimal? ValorQuitacaoAntecipada { get; set; }

    public DateTime DataPrimeiroVencimento { get; set; }

    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;

    public List<MovimentacaoFinanceira> Parcelas { get; set; } = new();
}
