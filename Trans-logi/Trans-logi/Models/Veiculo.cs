namespace Trans_logi.Models;

public class Veiculo
{
    // Gerado pelo banco (identity). 0 = ainda não gravado.
    public long Id { get; set; }

    public string Placa { get; set; } = string.Empty;

    public string Marca { get; set; } = string.Empty;

    public string Modelo { get; set; } = string.Empty;

    public int Ano { get; set; }

    // Capacidade de carga em toneladas.
    public decimal CapacidadeToneladas { get; set; }

    // Quilometragem acumulada. Quem atualiza é o fechamento de viagem (US08), não o cadastro.
    public decimal HodometroKm { get; set; }

    public StatusVeiculo Status { get; set; } = StatusVeiculo.Disponivel;

    public DateTime? CriadoEm { get; set; }
}
