using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;
using Trans_logi.Models;

namespace Trans_logi.Data;

// Linha da tabela "veiculos" no Supabase (Postgres). As telas usam Veiculo (modelo de domínio);
// a conversão fica toda aqui, igual ao MovimentacaoRow.
[Table("veiculos")]
public class VeiculoRow : BaseModel
{
    [PrimaryKey("id", false)]
    public long Id { get; set; }

    [Column("placa")]
    public string Placa { get; set; } = string.Empty;

    [Column("marca")]
    public string Marca { get; set; } = string.Empty;

    [Column("modelo")]
    public string Modelo { get; set; } = string.Empty;

    [Column("ano")]
    public int? Ano { get; set; }

    [Column("capacidade_t")]
    public decimal? CapacidadeToneladas { get; set; }

    [Column("km_atual")]
    public decimal KmAtual { get; set; }

    [Column("status")]
    public string? Status { get; set; } = "disponivel";            // disponivel | em_viagem | manutencao

    // Só leitura: no insert vai nulo e o banco preenche com now().
    // empresa_id também não é enviado: o banco preenche com public.minha_empresa() (veja sql/03_ajustes_frota.sql).
    [Column("created_at")]
    public DateTime? CriadoEm { get; set; }

    public static VeiculoRow From(Veiculo v) => new()
    {
        Id = v.Id,
        Placa = v.Placa,
        Marca = v.Marca,
        Modelo = v.Modelo,
        Ano = v.Ano,
        CapacidadeToneladas = v.CapacidadeToneladas,
        KmAtual = v.HodometroKm,
        Status = StatusTexto(v.Status)
    };

    public Veiculo ToDomain() => new()
    {
        Id = Id,
        Placa = Placa,
        Marca = Marca,
        Modelo = Modelo,
        Ano = Ano ?? 0,
        CapacidadeToneladas = CapacidadeToneladas ?? 0,
        HodometroKm = KmAtual,
        Status = Status switch
        {
            "em_viagem" => StatusVeiculo.EmViagem,
            "manutencao" => StatusVeiculo.Manutencao,
            _ => StatusVeiculo.Disponivel
        },
        CriadoEm = CriadoEm
    };

    private static string StatusTexto(StatusVeiculo s) => s switch
    {
        StatusVeiculo.EmViagem => "em_viagem",
        StatusVeiculo.Manutencao => "manutencao",
        _ => "disponivel"
    };
}
