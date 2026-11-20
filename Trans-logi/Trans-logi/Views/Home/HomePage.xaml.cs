using Trans_logi.Controls;
using Trans_logi.Helpers;
using Trans_logi.Services.Auth;
using Trans_logi.Services.Financeiro;

namespace Trans_logi.Views.Home;

public partial class HomePage : ContentPage
{
    // Dados de exemplo do gráfico (os mesmos do protótipo).
    // Quando o motor financeiro existir, estes valores virão dele.
    private static readonly string[] RotulosPadrao = { "Abr", "Mai", "Jun", "Jul", "Ago", "Set" };
    private static readonly double[] EntradasPadrao = { 28000, 31000, 26500, 33200, 30100, 35400 };
    private static readonly double[] SaidasPadrao = { 19000, 21000, 17800, 20500, 19900, 22100 };

    public HomePage()
    {
        InitializeComponent();
        Motion.AttachPressFeedback(this);

        AplicarPerfil();

        DesenharGrafico(RotulosPadrao, EntradasPadrao, SaidasPadrao);
    }

    private void OnPeriodoTapped(object? sender, TappedEventArgs e)
    {
        var periodo = e.Parameter as string ?? "mes";

        Chips.Aplicar(ChipMes, ChipMesLabel, periodo == "mes");
        Chips.Aplicar(ChipAno, ChipAnoLabel, periodo == "ano");
        Chips.Aplicar(ChipCustom, ChipCustomLabel, periodo == "custom");

        switch (periodo)
        {
            case "ano":
                DesenharGrafico(
                    new[] { "Mar", "Abr", "Mai", "Jun", "Jul", "Ago" },
                    new double[] { 28000, 31000, 26500, 33200, 30100, 35400 },
                    new double[] { 19000, 21000, 17800, 20500, 19900, 22100 });
                break;
            case "custom":
                DesenharGrafico(
                    new[] { "01/09", "04/09", "07/09", "10/09" },
                    new double[] { 3100, 4200, 2900, 5100 },
                    new double[] { 1800, 2400, 1600, 2900 });
                break;
            default:
                DesenharGrafico(
                    new[] { "Sem 1", "Sem 2", "Sem 3", "Sem 4" },
                    new double[] { 8200, 9100, 7600, 10400 },
                    new double[] { 5100, 6200, 4800, 5900 });
                break;
        }
    }

    private void OnRankTapped(object? sender, TappedEventArgs e)
    {
        bool rotas = (e.Parameter as string) != "veiculos";

        Chips.Aplicar(BtnRankRotas, BtnRankRotasLabel, rotas, "#2B2F34");
        Chips.Aplicar(BtnRankVeiculos, BtnRankVeiculosLabel, !rotas, "#2B2F34");

        ListaRankRotas.IsVisible = rotas;
        ListaRankVeiculos.IsVisible = !rotas;
    }

    private void DesenharGrafico(string[] rotulos, double[] entradas, double[] saidas)
    {
        GraficoGrid.Children.Clear();
        GraficoGrid.ColumnDefinitions.Clear();

        double max = Math.Max(entradas.Max(), saidas.Max());
        if (max <= 0) max = 1;

        for (int i = 0; i < rotulos.Length; i++)
        {
            GraficoGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

            var barras = new HorizontalStackLayout
            {
                Spacing = 3,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.End
            };
            barras.Children.Add(Barra(entradas[i] / max * 110, "#2E7D5B"));
            barras.Children.Add(Barra(saidas[i] / max * 110, "#B23A2E"));
            Grid.SetColumn(barras, i);
            Grid.SetRow(barras, 0);
            GraficoGrid.Children.Add(barras);

            var rotulo = new Label
            {
                Text = rotulos[i],
                FontSize = 10,
                TextColor = Color.FromArgb("#5B6470"),
                HorizontalOptions = LayoutOptions.Center
            };
            Grid.SetColumn(rotulo, i);
            Grid.SetRow(rotulo, 1);
            GraficoGrid.Children.Add(rotulo);
        }
    }

    private static BoxView Barra(double altura, string cor) => new BoxView
    {
        Color = Color.FromArgb(cor),
        CornerRadius = new CornerRadius(4, 4, 0, 0),
        WidthRequest = 14,
        HeightRequest = Math.Max(2, altura),
        VerticalOptions = LayoutOptions.End
    };

    // Cada perfil só vê os blocos que lhe dizem respeito (reavaliado toda vez que a tela aparece).
    private void AplicarPerfil()
    {
        BlocoFinTopo.IsVisible = Sessao.PodeVerFinanceiro;
        BlocoFinGraficos.IsVisible = Sessao.PodeVerFinanceiro;
        BlocoFrotaKpi.IsVisible = Sessao.PodeVerFrota;
        BlocoFrotaRank.IsVisible = Sessao.PodeVerFrota;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!await Sessao.GarantirAcessoAsync("Home"))
            return;
        AplicarPerfil();

        _ = Motion.EnterPageAsync(this);
    }
}
