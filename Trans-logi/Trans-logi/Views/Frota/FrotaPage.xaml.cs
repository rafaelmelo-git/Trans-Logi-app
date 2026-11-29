using Trans_logi.Controllers;
using Trans_logi.Controls;
using Trans_logi.Helpers;
using Trans_logi.Services.Auth;

namespace Trans_logi.Views.Frota;

public partial class FrotaPage : ContentPage
{
    private readonly FrotaController _controller;
    private string _filtroAtual = "todos";
    private bool _salvando;

    public FrotaPage() : this(
        IPlatformApplication.Current!.Services.GetRequiredService<FrotaController>())
    {
    }

    public FrotaPage(FrotaController controller)
    {
        InitializeComponent();
        Motion.AttachPressFeedback(this);
        _controller = controller;
    }

    private void OnChipTapped(object? sender, TappedEventArgs e)
    {
        _filtroAtual = e.Parameter as string ?? "todos";

        Chips.Aplicar(ChipTodos, ChipTodosLabel, _filtroAtual == "todos");
        Chips.Aplicar(ChipDisp, ChipDispLabel, _filtroAtual == "disponivel");
        Chips.Aplicar(ChipViagem, ChipViagemLabel, _filtroAtual == "andamento");

        AtualizarLista();
    }

    // A View só pede ao Controller os cards do filtro atual e entrega para o BindableLayout desenhar.
    private void AtualizarLista()
    {
        var cards = _controller.Filtrar(_filtroAtual);
        BindableLayout.SetItemsSource(ListaFrota, cards);
        SemVeiculos.IsVisible = cards.Count == 0;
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

        PlacaErro.IsVisible = false;
    }

    private async void OnSalvarVeiculo(object? sender, EventArgs e)
    {
        if (_salvando)
            return;

        _salvando = true;
        BtnSalvar.IsEnabled = false;

        try
        {
            var resultado = await _controller.CadastrarAsync(
                PlacaEntry.Text, Marca.Text, Modelo.Text, Ano.Text, Capacidade.Text);

            if (!resultado.Sucesso)
            {
                // A tela só tem o espaço de erro da placa; os demais campos avisam por toast.
                if (resultado.Campo == CampoVeiculo.Placa)
                {
                    PlacaErroTexto.Text = resultado.Mensagem;
                    PlacaErro.IsVisible = true;
                }
                else
                {
                    Toast.Mostrar(resultado.Mensagem);
                }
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

            AtualizarLista();
        }
        finally
        {
            _salvando = false;
            BtnSalvar.IsEnabled = true;
        }
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!await Sessao.GarantirAcessoAsync("Frota"))
            return;

        _ = Motion.EnterPageAsync(this);

        try
        {
            await _controller.CarregarAsync();
            AtualizarLista();
        }
        catch (Exception ex)
        {
            Toast.Mostrar($"Erro ao carregar a frota: {ex.Message}");
        }
    }
}
