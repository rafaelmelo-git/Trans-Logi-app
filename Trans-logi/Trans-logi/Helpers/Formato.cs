using System.Globalization;

namespace Trans_logi.Helpers;

public static class Formato
{
    public static readonly CultureInfo PtBr = new CultureInfo("pt-BR");

    // Aceita "3150", "3150.50" e "3150,50".
    public static bool TentarNumero(string? texto, out double valor)
    {
        valor = 0;
        if (string.IsNullOrWhiteSpace(texto))
            return false;

        return double.TryParse(texto.Trim().Replace(',', '.'),
            NumberStyles.Float, CultureInfo.InvariantCulture, out valor);
    }

    public static bool TentarDecimal(string? texto, out decimal valor)
    {
        valor = 0m;
        if (string.IsNullOrWhiteSpace(texto))
            return false;

        return decimal.TryParse(texto.Trim().Replace(',', '.'),
            NumberStyles.Float, CultureInfo.InvariantCulture, out valor);
    }

    public static string Moeda(double valor) => "R$ " + valor.ToString("N2", PtBr);
    public static string Moeda(decimal valor) => "R$ " + valor.ToString("N2", PtBr);
}
