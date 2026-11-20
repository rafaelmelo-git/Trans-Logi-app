using System.Runtime.CompilerServices;
using Trans_logi.Helpers;

namespace Trans_logi.Controls;

// Abre e fecha os painéis de formulário (bottom sheets) de cada tela, agora com animação:
// o fundo escuro aparece suavemente e o painel sobe da base da tela (e desce ao fechar).
// A assinatura dos métodos é a mesma de antes, então o código das telas não muda.
public static class Painel
{
    private const double OpacidadeFundo = 0.45;   // mesma opacidade definida no XAML

    private sealed class Estado
    {
        public int Versao;
    }

    private static readonly ConditionalWeakTable<Grid, Estado> Estados = new();

    public static void Abrir(Grid overlay, Border painel, double alturaPagina)
    {
        var estado = Estados.GetOrCreateValue(overlay);
        estado.Versao++;

        EsconderPaineis(overlay);
        if (alturaPagina > 0)
            painel.MaximumHeightRequest = Math.Max(240, alturaPagina * 0.88);

        var fundo = overlay.Children.OfType<BoxView>().FirstOrDefault();

        // Estado inicial da animação: painel fora da tela e fundo transparente.
        painel.CancelAnimations();
        painel.TranslationY = alturaPagina > 0 ? alturaPagina : 640;

        if (fundo is not null)
        {
            fundo.CancelAnimations();
            fundo.Opacity = 0;
        }

        painel.IsVisible = true;
        overlay.IsVisible = true;

        _ = AnimarAberturaAsync(painel, fundo);
    }

    public static void Fechar(Grid overlay)
    {
        var estado = Estados.GetOrCreateValue(overlay);
        int versao = ++estado.Versao;

        var painel = overlay.Children.OfType<Border>().FirstOrDefault(b => b.IsVisible);
        var fundo = overlay.Children.OfType<BoxView>().FirstOrDefault();

        if (painel is null || !overlay.IsVisible)
        {
            EsconderPaineis(overlay);
            overlay.IsVisible = false;
            return;
        }

        _ = AnimarFechamentoAsync(overlay, painel, fundo, estado, versao);
    }

    private static Task AnimarAberturaAsync(Border painel, BoxView? fundo)
    {
        var tarefas = new List<Task>
        {
            Motion.TranslateAsync(painel, 0, 0, 300, Easing.CubicOut)
        };

        if (fundo is not null)
            tarefas.Add(Motion.FadeAsync(fundo, OpacidadeFundo, 240, Easing.CubicOut));

        return Task.WhenAll(tarefas);
    }

    private static async Task AnimarFechamentoAsync(Grid overlay, Border painel, BoxView? fundo, Estado estado, int versao)
    {
        painel.CancelAnimations();
        fundo?.CancelAnimations();

        double distancia = Math.Max(painel.Height, 300) + 40;

        var tarefas = new List<Task>
        {
            Motion.TranslateAsync(painel, 0, distancia, 230, Easing.CubicIn)
        };

        if (fundo is not null)
            tarefas.Add(Motion.FadeAsync(fundo, 0, 210, Easing.CubicIn));

        await Task.WhenAll(tarefas);

        // Se o painel foi aberto de novo durante a animação, não esconde nada.
        if (versao != estado.Versao)
            return;

        EsconderPaineis(overlay);
        overlay.IsVisible = false;
        painel.TranslationY = 0;

        if (fundo is not null)
            fundo.Opacity = OpacidadeFundo;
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
