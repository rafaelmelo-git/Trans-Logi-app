namespace Telas.Controles;

// Abre e fecha os painéis de formulário (bottom sheets) de cada tela.
// O "overlay" é um Grid com o fundo escuro + um ou mais Border (os painéis).
public static class Painel
{
    public static void Abrir(Grid overlay, Border painel, double alturaPagina)
    {
        EsconderPaineis(overlay);
        if (alturaPagina > 0)
            painel.MaximumHeightRequest = Math.Max(240, alturaPagina * 0.88);
        painel.IsVisible = true;
        overlay.IsVisible = true;
    }

    public static void Fechar(Grid overlay)
    {
        EsconderPaineis(overlay);
        overlay.IsVisible = false;
    }

    private static void EsconderPaineis(Grid overlay)
    {
        foreach (var filho in overlay.Children)
        {
            if (filho is Border b)
                b.IsVisible = false;
        }
    }
}
