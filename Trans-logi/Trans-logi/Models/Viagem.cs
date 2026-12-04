namespace Trans_logi.Models;

public enum StatusViagem
{
    EmAndamento,
    Concluida
}

public class Viagem
{
    public long Id { get; set; }
    public long VeiculoId { get; set; }
    public long MotoristaId { get; set; }
    public long? RotaId { get; set; }
    public decimal KmInicial { get; set; }
    public decimal? KmFinal { get; set; }
    public DateTime DataInicio { get; set; }
    public DateTime? DataFim { get; set; }
    public string Origem { get; set; } = string.Empty;
    public string Destino { get; set; } = string.Empty;
    public StatusViagem Status { get; set; } = StatusViagem.EmAndamento;

    // US08: Hodômetro final - Hodômetro inicial (o banco também calcula e grava esse valor).
    public decimal? KmRodados => KmFinal.HasValue ? KmFinal.Value - KmInicial : null;

    public string Trecho =>
        string.IsNullOrWhiteSpace(Origem) && string.IsNullOrWhiteSpace(Destino)
            ? $"Viagem #{Id}"
            : $"{Origem} → {Destino}";
}
