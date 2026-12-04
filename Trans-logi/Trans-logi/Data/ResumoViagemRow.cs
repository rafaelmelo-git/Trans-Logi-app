using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;
using Trans_logi.Models;

namespace Trans_logi.Data;

// View vw_resumo_viagem (somente leitura).
[Table("vw_resumo_viagem")]
public class ResumoViagemRow : BaseModel
{
    [PrimaryKey("viagem_id", false)]
    public long ViagemId { get; set; }

    [Column("receitas")]
    public decimal Receitas { get; set; }

    [Column("despesas")]
    public decimal Despesas { get; set; }

    [Column("resultado")]
    public decimal Resultado { get; set; }

    [Column("km_rodados")]
    public decimal? KmRodados { get; set; }

    [Column("custo_por_km")]
    public decimal? CustoPorKm { get; set; }

    [Column("litros")]
    public decimal? Litros { get; set; }

    [Column("consumo_km_l")]
    public decimal? ConsumoKmL { get; set; }

    public ResumoViagem ToDomain() => new()
    {
        ViagemId = ViagemId,
        Receitas = Receitas,
        Despesas = Despesas,
        Resultado = Resultado,
        KmRodados = KmRodados,
        CustoPorKm = CustoPorKm,
        Litros = Litros,
        ConsumoKmPorLitro = ConsumoKmL
    };
}
