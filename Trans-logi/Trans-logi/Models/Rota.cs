using Trans_logi.Helpers;

namespace Trans_logi.Models;

public class Rota
{
    public long Id { get; set; }
    public string Origem { get; set; } = string.Empty;
    public string Destino { get; set; } = string.Empty;
    public decimal? DistanciaKm { get; set; }

    // Texto mostrado nos seletores.
    public string Rotulo =>
        DistanciaKm is > 0
            ? $"{Origem} → {Destino} ({DistanciaKm.Value.ToString("N0", Formato.PtBr)} km)"
            : $"{Origem} → {Destino}";
}
