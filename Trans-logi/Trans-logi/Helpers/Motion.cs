namespace Trans_logi.Helpers;

/// <summary>
/// Ponto único de animação do app. Ajuste as durações e as curvas aqui
/// e todas as telas mudam juntas.
/// </summary>
public static class Motion
{
    /// <summary>Coloque AutomationId = "no-feedback" num elemento para ele NÃO ter o efeito de toque.</summary>
    public const string NoFeedback = "no-feedback";

    private const string PressTag = "motion-press";

    // ---- Envoltórios: o MAUI 9+ usa os métodos "...Async"; versões anteriores usam os antigos ----
    public static async Task FadeAsync(VisualElement view, double opacity, uint length = 220, Easing? easing = null)
    {
#if NET9_0_OR_GREATER
        await view.FadeToAsync(opacity, length, easing ?? Easing.CubicOut);
#else
        await view.FadeTo(opacity, length, easing ?? Easing.CubicOut);
#endif
    }

    public static async Task TranslateAsync(VisualElement view, double x, double y, uint length = 220, Easing? easing = null)
    {
#if NET9_0_OR_GREATER
        await view.TranslateToAsync(x, y, length, easing ?? Easing.CubicOut);
#else
        await view.TranslateTo(x, y, length, easing ?? Easing.CubicOut);
#endif
    }

    public static async Task ScaleAsync(VisualElement view, double scale, uint length = 150, Easing? easing = null)
    {
#if NET9_0_OR_GREATER
        await view.ScaleToAsync(scale, length, easing ?? Easing.CubicOut);
#else
        await view.ScaleTo(scale, length, easing ?? Easing.CubicOut);
#endif
    }

    // ---- Entrada de tela: o conteúdo inteiro aparece de uma vez, com uma subida curta ----
    // Antes eram até 8 blocos animados em cascata; no Android isso pesava e deixava a troca de aba "picada".
    // Animar um bloco só é bem mais leve e fica contínuo.
    public static Task EnterPageAsync(ContentPage page)
    {
        if (page.Content is not Grid raiz)
            return Task.CompletedTask;

        var rolagem = raiz.Children.OfType<ScrollView>().FirstOrDefault();
        if (rolagem?.Content is not View conteudo)
            return Task.CompletedTask;

        conteudo.CancelAnimations();
        conteudo.Opacity = 0;
        conteudo.TranslationY = 10;

        return Task.WhenAll(
            FadeAsync(conteudo, 1, 220, Easing.CubicOut),
            TranslateAsync(conteudo, 0, 0, 220, Easing.CubicOut));
    }

    /// <summary>
    /// Faz os itens aparecerem um após o outro. A preparação (opacidade 0) acontece
    /// de forma síncrona, então não existe "piscada" antes da animação começar.
    /// </summary>
    public static Task StaggerAsync(IEnumerable<View> items, int stepMs = 35, int max = 8, double distance = 12)
    {
        var animados = items.Take(max).ToList();

        foreach (var v in animados)
        {
            v.CancelAnimations();
            v.Opacity = 0;
            v.TranslationY = distance;
        }

        return Task.WhenAll(animados.Select((v, i) => RevealAsync(v, i * stepMs)));
    }

    private static async Task RevealAsync(View view, int delayMs)
    {
        if (delayMs > 0)
            await Task.Delay(delayMs);

        await Task.WhenAll(
            FadeAsync(view, 1, 260, Easing.CubicOut),
            TranslateAsync(view, 0, 0, 260, Easing.CubicOut));
    }

    // ---- Feedback de toque: o elemento "afunda" um pouco e volta com mola ----
    public static async Task PopAsync(View view)
    {
        var original = view.Scale;
        await ScaleAsync(view, original * 0.94, 70, Easing.CubicOut);
        await ScaleAsync(view, original, 150, Easing.SpringOut);
    }

    /// <summary>
    /// Percorre a tela e acrescenta o efeito de toque em tudo que já tem um TapGestureRecognizer
    /// (chips, abas, botão flutuante, linhas...). Não mexe nos handlers existentes.
    /// </summary>
    public static void AttachPressFeedback(Element raiz)
    {
        if (raiz is View view
            && view is not BoxView                       // o fundo escuro dos painéis não "pulsa"
            && view.AutomationId != NoFeedback
            && view.GestureRecognizers.OfType<TapGestureRecognizer>().Any()
            && !view.GestureRecognizers.Any(g => g is Element e && e.StyleId == PressTag))
        {
            var gesto = new TapGestureRecognizer { StyleId = PressTag };
            gesto.Tapped += async (sender, _) =>
            {
                if (sender is View alvo)
                    await PopAsync(alvo);
            };
            view.GestureRecognizers.Add(gesto);
        }

        if (raiz is IVisualTreeElement no)
        {
            foreach (var filho in no.GetVisualChildren())
            {
                if (filho is Element elemento)
                    AttachPressFeedback(elemento);
            }
        }
    }
}
