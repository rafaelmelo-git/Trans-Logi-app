namespace Telas.Controles;

public partial class ToastView : ContentView
{
    private int _contador;

    public ToastView()
    {
        InitializeComponent();
    }

    public async void Mostrar(string mensagem)
    {
        Mensagem.Text = mensagem;
        IsVisible = true;

        int atual = ++_contador;
        await Task.Delay(3200);

        // só esconde se nenhum aviso mais novo foi exibido nesse meio tempo
        if (atual == _contador)
            IsVisible = false;
    }
}
