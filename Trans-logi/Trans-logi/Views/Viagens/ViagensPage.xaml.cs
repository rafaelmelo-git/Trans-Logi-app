using Trans_logi.Controls;
using Trans_logi.Helpers;
using Trans_logi.Services.Auth;
using Trans_logi.Services.Financeiro;

namespace Trans_logi.Views.Viagens;

public partial class ViagensPage : ContentPage
{
    // Hodômetro inicial da viagem em andamento (dado de exemplo do protótipo).
    private const double HodometroInicial = 189410;

    public ViagensPage()
    {
        InitializeComponent();
        Motion.AttachPressFeedback(this);

        VeiculoPicker.ItemsSource = new List<string> { "Scania R450 — MER4K99", "Iveco Tector — QWE2B34" };
        RotaPicker.ItemsSource = new List<string> { "Belo Horizonte → São Paulo (586 km)", "Contagem → Salvador (1.372 km)" };
        MotoristaPicker.ItemsSource = new List<string> { "João Pereira" };
        ViagemFecharPicker.ItemsSource = new List<string> { "Belo Horizonte → São Paulo" };

        VeiculoPicker.SelectedIndex = 0;
        RotaPicker.SelectedIndex = 0;
        MotoristaPicker.SelectedIndex = 0;
        ViagemFecharPicker.SelectedIndex = 0;

        HodResultadoBox.IsVisible = false;
    }

    private void OnChipTapped(object? sender, TappedEventArgs e)
    {
        var filtro = e.Parameter as string ?? "todas";

        Chips.Aplicar(ChipTodas, ChipTodasLabel, filtro == "todas");
        Chips.Aplicar(ChipAndamento, ChipAndamentoLabel, filtro == "andamento");
        Chips.Aplicar(ChipConcluidas, ChipConcluidasLabel, filtro == "concluida");

        foreach (var item in ListaViagens.Children)
        {
            if (item is Border b)
                b.IsVisible = filtro == "todas" || b.StyleId == filtro;
        }
    }

    private void OnAbrirViagem(object? sender, EventArgs e)
    {
        Painel.Abrir(Overlay, PainelAbrir, Height);
    }

    private void OnAbrirFechamento(object? sender, EventArgs e)
    {
        HodFinal.Text = string.Empty;
        HodErro.IsVisible = false;
        HodResultadoBox.IsVisible = false;
        BtnConcluir.IsEnabled = false;
        BtnConcluir.Opacity = 0.4;
        Painel.Abrir(Overlay, PainelFechar, Height);
    }

    private void OnFecharPainel(object? sender, EventArgs e) => Painel.Fechar(Overlay);

    private void OnFundoTapped(object? sender, TappedEventArgs e) => Painel.Fechar(Overlay);

    private void OnConfirmarAbertura(object? sender, EventArgs e)
    {
        Painel.Fechar(Overlay);
        Toast.Mostrar("Viagem aberta. Se ficar offline, os dados sincronizam automaticamente depois.");
    }

    // Validação crítica do protótipo (US08): hodômetro final precisa ser maior que o inicial.
    private void OnHodFinalChanged(object? sender, TextChangedEventArgs e)
    {
        bool valido = Formato.TentarNumero(HodFinal.Text, out var final) && final > HodometroInicial;

        HodErro.IsVisible = !valido;
        HodResultadoBox.IsVisible = valido;
        BtnConcluir.IsEnabled = valido;
        BtnConcluir.Opacity = valido ? 1 : 0.4;

        if (valido)
            HodResultado.Text = (final - HodometroInicial).ToString("N0", Formato.PtBr) + " km";
    }

    private void OnConcluirViagem(object? sender, EventArgs e)
    {
        Painel.Fechar(Overlay);
        Toast.Mostrar("Viagem concluída. Custo por KM recalculado no relatório de rotas.");
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!await Sessao.GarantirAcessoAsync("Viagens"))
            return;

        _ = Motion.EnterPageAsync(this);
    }
}
