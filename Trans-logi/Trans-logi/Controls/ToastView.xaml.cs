using Trans_logi.Helpers;

namespace Trans_logi.Controls;

public partial class ToastView : ContentView
{
    private int _contador;

    public ToastView()
    {
        InitializeComponent();
    }

    // Aparece subindo + fade, fica ~3 s e some descendo. Avisos seguidos não se atropelam.
    public async void Mostrar(string mensagem)
    {
        Mensagem.Text = mensagem;
        int atual = ++_contador;

        this.CancelAnimations();

        if (!IsVisible)
        {
            Opacity = 0;
            TranslationY = 24;
            IsVisible = true;
        }

        await Task.WhenAll(
            Motion.FadeAsync(this, 1, 200, Easing.CubicOut),
            Motion.TranslateAsync(this, 0, 0, 220, Easing.CubicOut));

        await Task.Delay(3000);

        // só esconde se nenhum aviso mais novo foi exibido nesse meio tempo
        if (atual != _contador)
            return;

        await Task.WhenAll(
            Motion.FadeAsync(this, 0, 220, Easing.CubicIn),
            Motion.TranslateAsync(this, 0, 24, 220, Easing.CubicIn));

        if (atual == _contador)
            IsVisible = false;
    }
}
