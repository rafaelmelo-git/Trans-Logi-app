using Trans_logi.Controllers;
using Trans_logi.Controls;
using Trans_logi.Helpers;
using Trans_logi.Models;
using Trans_logi.Services.Auth;

namespace Trans_logi.Views.Viagens;

public partial class ViagensPage : ContentPage
{
    private readonly ViagensController _controller;
    private string _filtroAtual = "todas";
    private bool _ocupado;

    // O que está dentro de cada seletor (o índice do seletor aponta para estas listas).
    private List<Veiculo> _veiculosPicker = new();
    private List<Rota> _rotasPicker = new();
    private List<Motorista> _motoristasPicker = new();
    private List<Viagem> _abertasPicker = new();

    public ViagensPage() : this(
        IPlatformApplication.Current!.Services.GetRequiredService<ViagensController>())
    {
    }

    public ViagensPage(ViagensController controller)
    {
        InitializeComponent();
        Motion.AttachPressFeedback(this);
        _controller = controller;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!await Sessao.GarantirAcessoAsync("Viagens"))
            return;

        _ = Motion.EnterPageAsync(this);

        // Cada perfil vê só o que pode usar (US17/US18).
        BtnRota.IsVisible = _controller.PodeGerenciarRotas;

        Spinner.IsVisible = Spinner.IsRunning = true;
        try
        {
            await _controller.CarregarAsync();
            AtualizarLista();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Viagens] Falha ao carregar: {ex}");
            Toast.Mostrar("Não foi possível carregar as viagens. Verifique a conexão e tente de novo.");
        }
        finally
        {
            Spinner.IsVisible = Spinner.IsRunning = false;
        }
    }

    // ---------------------------------------------------------------- lista

    private void OnChipTapped(object? sender, TappedEventArgs e)
    {
        _filtroAtual = e.Parameter as string ?? "todas";

        Chips.Aplicar(ChipTodas, ChipTodasLabel, _filtroAtual == "todas");
        Chips.Aplicar(ChipAndamento, ChipAndamentoLabel, _filtroAtual == "andamento");
        Chips.Aplicar(ChipConcluidas, ChipConcluidasLabel, _filtroAtual == "concluida");

        AtualizarLista();
    }

    private void AtualizarLista()
    {
        var cards = _controller.Filtrar(_filtroAtual);
        BindableLayout.SetItemsSource(ListaViagens, cards);
        SemViagens.IsVisible = cards.Count == 0;
    }

    // ---------------------------------------------------------------- abrir viagem

    private void OnAbrirViagem(object? sender, EventArgs e)
    {
        _veiculosPicker = _controller.VeiculosDisponiveis.ToList();
        _rotasPicker = _controller.Rotas.ToList();
        _motoristasPicker = _controller.MotoristasParaAbrir.ToList();

        VeiculoPicker.ItemsSource = _veiculosPicker
            .Select(v => $"{v.Marca} {v.Modelo} — {v.Placa}".Trim())
            .ToList();
        RotaPicker.ItemsSource = _rotasPicker.Select(r => r.Rotulo).ToList();
        MotoristaPicker.ItemsSource = _motoristasPicker.Select(m => m.Nome).ToList();

        VeiculoPicker.SelectedIndex = -1;
        RotaPicker.SelectedIndex = -1;
        KmInicial.Text = string.Empty;
        AbrirErro.IsVisible = false;

        // Operador: abre sempre em nome dele (o banco também exige isso).
        MotoristaBox.IsVisible = !_controller.EhOperador;
        MotoristaFixo.IsVisible = _controller.EhOperador;
        if (_controller.EhOperador)
        {
            if (_motoristasPicker.Count > 0)
            {
                MotoristaFixo.Text = $"Motorista: {_motoristasPicker[0].Nome}";
                MotoristaFixo.TextColor = Color.FromArgb("#1E2124");
            }
            else
            {
                MotoristaFixo.Text = "Seu usuário ainda não está vinculado a um motorista. Peça ao administrador para aprovar o seu acesso de novo.";
                MotoristaFixo.TextColor = Color.FromArgb("#B23A2E");
            }
        }
        else if (_motoristasPicker.Count == 1)
        {
            MotoristaPicker.SelectedIndex = 0;
        }

        // Avisos de pré-requisito.
        string? aviso = null;
        if (_veiculosPicker.Count == 0)
            aviso = "Nenhum veículo disponível no momento.";
        else if (_rotasPicker.Count == 0)
            aviso = _controller.PodeGerenciarRotas
                ? "Cadastre uma rota primeiro (botão \"Cadastrar rota\")."
                : "Nenhuma rota cadastrada. Peça ao gestor para cadastrar.";

        AbrirAviso.Text = aviso;
        AbrirAviso.IsVisible = aviso is not null;

        Painel.Abrir(Overlay, PainelAbrir, Height);
    }

    // Ao escolher o veículo, o hodômetro inicial já vem com o último registrado (o usuário pode aumentar, nunca diminuir).
    private void OnVeiculoChanged(object? sender, EventArgs e)
    {
        var indice = VeiculoPicker.SelectedIndex;
        if (indice < 0 || indice >= _veiculosPicker.Count)
            return;

        KmInicial.Text = _veiculosPicker[indice].HodometroKm.ToString("0.##", Formato.PtBr);
        AbrirErro.IsVisible = false;
    }

    private async void OnConfirmarAbertura(object? sender, EventArgs e)
    {
        if (_ocupado)
            return;

        _ocupado = true;
        BtnConfirmarAbertura.IsEnabled = false;
        try
        {
            var veiculo = ItemOuNulo(_veiculosPicker, VeiculoPicker.SelectedIndex);
            var rota = ItemOuNulo(_rotasPicker, RotaPicker.SelectedIndex);
            var motorista = _controller.EhOperador
                ? _motoristasPicker.FirstOrDefault()
                : ItemOuNulo(_motoristasPicker, MotoristaPicker.SelectedIndex);

            var resultado = await _controller.AbrirAsync(veiculo, rota, motorista, KmInicial.Text);

            if (!resultado.Sucesso)
            {
                AbrirErro.Text = resultado.Mensagem;
                AbrirErro.IsVisible = true;
                return;
            }

            Painel.Fechar(Overlay);
            Toast.Mostrar(resultado.Mensagem);
            AtualizarLista();
        }
        finally
        {
            _ocupado = false;
            BtnConfirmarAbertura.IsEnabled = true;
        }
    }

    // ---------------------------------------------------------------- fechar viagem

    private void OnAbrirFechamento(object? sender, EventArgs e)
    {
        _abertasPicker = _controller.EmAndamento.ToList();

        if (_abertasPicker.Count == 0)
        {
            Toast.Mostrar("Não há viagem em andamento para fechar.");
            return;
        }

        ViagemFecharPicker.ItemsSource = _abertasPicker.Select(v => v.Trecho).ToList();
        ViagemFecharPicker.SelectedIndex = _abertasPicker.Count == 1 ? 0 : -1;

        HodFinal.Text = string.Empty;
        HodErro.IsVisible = false;
        HodResultadoBox.IsVisible = false;
        BtnConcluir.IsEnabled = false;

        if (_abertasPicker.Count > 1)
            KmInicialInfo.Text = "—";

        Painel.Abrir(Overlay, PainelFechar, Height);
    }

    private void OnViagemFecharChanged(object? sender, EventArgs e)
    {
        var viagem = ItemOuNulo(_abertasPicker, ViagemFecharPicker.SelectedIndex);
        KmInicialInfo.Text = viagem is null ? "—" : $"{ViagensController.Km(viagem.KmInicial)} km";
        ValidarHodometro();
    }

    private void OnHodFinalChanged(object? sender, TextChangedEventArgs e) => ValidarHodometro();

    // US08 (validação crítica): mostra o erro na hora e mantém "Concluir viagem" BLOQUEADO enquanto o final não for maior que o inicial.
    private void ValidarHodometro()
    {
        var viagem = ItemOuNulo(_abertasPicker, ViagemFecharPicker.SelectedIndex);

        if (viagem is null || string.IsNullOrWhiteSpace(HodFinal.Text))
        {
            HodErro.IsVisible = false;
            HodResultadoBox.IsVisible = false;
            BtnConcluir.IsEnabled = false;
            return;
        }

        if (ViagensController.ValidarKmFinal(viagem, HodFinal.Text, out var rodados))
        {
            HodErro.IsVisible = false;
            HodResultado.Text = $"{ViagensController.Km(rodados)} km";
            HodResultadoBox.IsVisible = true;
            BtnConcluir.IsEnabled = !_ocupado;
        }
        else
        {
            HodErro.Text = $"O hodômetro final deve ser maior que o inicial ({ViagensController.Km(viagem.KmInicial)} km).";
            HodErro.IsVisible = true;
            HodResultadoBox.IsVisible = false;
            BtnConcluir.IsEnabled = false;
        }
    }

    private async void OnConcluirViagem(object? sender, EventArgs e)
    {
        if (_ocupado)
            return;

        _ocupado = true;
        BtnConcluir.IsEnabled = false;
        try
        {
            var viagem = ItemOuNulo(_abertasPicker, ViagemFecharPicker.SelectedIndex);
            var resultado = await _controller.FecharAsync(viagem, HodFinal.Text);

            if (!resultado.Sucesso)
            {
                HodErro.Text = resultado.Mensagem;
                HodErro.IsVisible = true;
                return;
            }

            Painel.Fechar(Overlay);
            Toast.Mostrar(resultado.Mensagem);
            AtualizarLista();
        }
        finally
        {
            _ocupado = false;
            ValidarHodometro();
        }
    }

    // ---------------------------------------------------------------- rotas (US07)

    private void OnAbrirRota(object? sender, EventArgs e)
    {
        RotaOrigem.Text = string.Empty;
        RotaDestino.Text = string.Empty;
        RotaDistancia.Text = string.Empty;
        RotaErro.IsVisible = false;
        Painel.Abrir(Overlay, PainelRota, Height);
    }

    private async void OnSalvarRota(object? sender, EventArgs e)
    {
        if (_ocupado)
            return;

        _ocupado = true;
        BtnSalvarRota.IsEnabled = false;
        try
        {
            var resultado = await _controller.CadastrarRotaAsync(RotaOrigem.Text, RotaDestino.Text, RotaDistancia.Text);

            if (!resultado.Sucesso)
            {
                RotaErro.Text = resultado.Mensagem;
                RotaErro.IsVisible = true;
                return;
            }

            Painel.Fechar(Overlay);
            Toast.Mostrar(resultado.Mensagem);
        }
        finally
        {
            _ocupado = false;
            BtnSalvarRota.IsEnabled = true;
        }
    }

    // ---------------------------------------------------------------- painéis

    private void OnFecharPainel(object? sender, EventArgs e) => Painel.Fechar(Overlay);

    private void OnFundoTapped(object? sender, TappedEventArgs e) => Painel.Fechar(Overlay);

    private static T? ItemOuNulo<T>(List<T> lista, int indice) where T : class =>
        indice >= 0 && indice < lista.Count ? lista[indice] : null;
}
