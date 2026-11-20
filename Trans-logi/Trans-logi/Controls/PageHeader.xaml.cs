using Trans_logi.Services.Auth;

namespace Trans_logi.Controls;

public partial class PageHeader : ContentView
{
    public static readonly BindableProperty TituloProperty =
        BindableProperty.Create(nameof(Titulo), typeof(string), typeof(PageHeader), string.Empty,
            propertyChanged: (b, _, n) => ((PageHeader)b).TituloLabel.Text = n as string);

    public static readonly BindableProperty SubtituloProperty =
        BindableProperty.Create(nameof(Subtitulo), typeof(string), typeof(PageHeader), string.Empty,
            propertyChanged: (b, _, n) => ((PageHeader)b).SubtituloLabel.Text = n as string);

    public string Titulo
    {
        get => (string)GetValue(TituloProperty);
        set => SetValue(TituloProperty, value);
    }

    public string Subtitulo
    {
        get => (string)GetValue(SubtituloProperty);
        set => SetValue(SubtituloProperty, value);
    }

    public PageHeader()
    {
        InitializeComponent();
        BadgeLabel.Text = Sessao.PerfilTexto;
    }
}
