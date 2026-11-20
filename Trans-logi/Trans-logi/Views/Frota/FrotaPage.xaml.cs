using Trans_logi.Services.Auth;
using Trans_logi.Helpers;
using Trans_logi.Controls;

namespace Trans_logi.Views.Frota;

public partial class FrotaPage : ContentPage
{
    // Placas já cadastradas (dados de exemplo do protótipo).
    private static readonly string[] PlacasExistentes = { "ABC1D23", "MER4K99", "QWE2B34" };

    public FrotaPage()
    {
        InitializeComponent();
        Motion.AttachPressFeedback(this);
    }

    private void OnChipTapped(object? sender, TappedEventArgs e)
    {
        var filtro = e.Parameter as string ?? "todos";

        Chips.Aplicar(ChipTodos, ChipTodosLabel, filtro == "todos");
        Chips.Aplicar(ChipDisp, ChipDispLabel, filtro == "disponivel");
        Chips.Aplicar(ChipViagem, ChipViagemLabel, filtro == "andamento");

        foreach (var item in ListaFrota.Children)
        {
            if (item is Border b)
                b.IsVisible = filtro == "todos" || b.StyleId == filtro;
        }
    }

    private void OnAbrirVeiculo(object? sender, EventArgs e)
    {
        PlacaErro.IsVisible = false;
        Painel.Abrir(Overlay, PainelVeiculo, Height);
    }

    private void OnFecharPainel(object? sender, EventArgs e) => Painel.Fechar(Overlay);

    private void OnFundoTapped(object? sender, TappedEventArgs e) => Painel.Fechar(Overlay);

    private void OnPlacaChanged(object? sender, TextChangedEventArgs e)
    {
        var maiuscula = (e.NewTextValue ?? string.Empty).ToUpperInvariant();
        if (maiuscula != e.NewTextValue)
            PlacaEntry.Text = maiuscula;
    }

    private void OnSalvarVeiculo(object? sender, EventArgs e)
    {
        var placa = (PlacaEntry.Text ?? string.Empty).Trim().ToUpperInvariant();

        if (placa.Length == 0)
        {
            PlacaErroTexto.Text = "Informe a placa do veículo.";
            PlacaErro.IsVisible = true;
            return;
        }

        if (PlacasExistentes.Contains(placa))
        {
            PlacaErroTexto.Text = "Já existe um veículo com esta placa.";
            PlacaErro.IsVisible = true;
            return;
        }

        PlacaErro.IsVisible = false;
        Painel.Fechar(Overlay);
        Toast.Mostrar("Veículo cadastrado na frota.");

        PlacaEntry.Text = string.Empty;
        Marca.Text = string.Empty;
        Modelo.Text = string.Empty;
        Ano.Text = string.Empty;
        Capacidade.Text = string.Empty;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!await Sessao.GarantirAcessoAsync("Frota"))
            return;

        _ = Motion.EnterPageAsync(this);
    }
}
