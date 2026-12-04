namespace Trans_logi.Models;

// US10: números somados de uma viagem (calculados no banco pela view vw_resumo_viagem).
public class ResumoViagem
{
    public long ViagemId { get; set; }
    public decimal Receitas { get; set; }
    public decimal Despesas { get; set; }
    public decimal Resultado { get; set; }
    public decimal? KmRodados { get; set; }
    public decimal? CustoPorKm { get; set; }
    public decimal? Litros { get; set; }
    public decimal? ConsumoKmPorLitro { get; set; }
}
