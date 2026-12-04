using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;
using Trans_logi.Models;

namespace Trans_logi.Data;

// Linha da tabela "rotas". A empresa (empresa_id) é preenchida pelo banco: não é mapeada aqui
// de propósito, senão o app mandaria "null" e anularia o valor padrão.
[Table("rotas")]
public class RotaRow : BaseModel
{
    [PrimaryKey("id", false)]
    public long Id { get; set; }

    [Column("origem")]
    public string Origem { get; set; } = string.Empty;

    [Column("destino")]
    public string Destino { get; set; } = string.Empty;

    [Column("distancia_km")]
    public decimal? DistanciaKm { get; set; }

    public static RotaRow From(Rota r) => new()
    {
        Origem = r.Origem.Trim(),
        Destino = r.Destino.Trim(),
        DistanciaKm = r.DistanciaKm
    };

    public Rota ToDomain() => new()
    {
        Id = Id,
        Origem = Origem,
        Destino = Destino,
        DistanciaKm = DistanciaKm
    };
}
