using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;
using Trans_logi.Models;

namespace Trans_logi.Data;

// Linha da tabela "viagens". O app só LÊ por aqui: abrir e fechar passam pelas funções
// abrir_viagem e fechar_viagem do banco (que validam tudo e atualizam o veículo junto).
[Table("viagens")]
public class ViagemRow : BaseModel
{
    [PrimaryKey("id", false)]
    public long Id { get; set; }

    [Column("veiculo_id")]
    public long VeiculoId { get; set; }

    [Column("motorista_id")]
    public long MotoristaId { get; set; }

    [Column("rota_id")]
    public long? RotaId { get; set; }

    [Column("km_inicial")]
    public decimal KmInicial { get; set; }

    [Column("km_final")]
    public decimal? KmFinal { get; set; }

    [Column("data_inicio")]
    public DateTime DataInicio { get; set; }

    [Column("data_fim")]
    public DateTime? DataFim { get; set; }

    [Column("origem")]
    public string? Origem { get; set; }

    [Column("destino")]
    public string? Destino { get; set; }

    [Column("status")]
    public string Status { get; set; } = "em_andamento";

    public Viagem ToDomain() => new()
    {
        Id = Id,
        VeiculoId = VeiculoId,
        MotoristaId = MotoristaId,
        RotaId = RotaId,
        KmInicial = KmInicial,
        KmFinal = KmFinal,
        DataInicio = Local(DataInicio),
        DataFim = DataFim.HasValue ? Local(DataFim.Value) : null,
        Origem = Origem ?? string.Empty,
        Destino = Destino ?? string.Empty,
        Status = Status == "em_andamento" ? StatusViagem.EmAndamento : StatusViagem.Concluida
    };

    private static DateTime Local(DateTime d) =>
        d.Kind == DateTimeKind.Utc ? d.ToLocalTime() : d;
}
