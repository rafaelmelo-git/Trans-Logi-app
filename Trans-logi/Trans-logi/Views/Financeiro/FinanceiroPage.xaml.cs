using System.Globalization;
using System.IO;
using System.Text;
using Microsoft.Maui.Media;
using Microsoft.Maui.Storage;
using Trans_logi.Controls;
using Trans_logi.Models;
using Trans_logi.Helpers;
using Trans_logi.Services.Auth;
using Trans_logi.Services.Financeiro;
using Trans_logi.Services.Viagens;
using MauiPath = Microsoft.Maui.Controls.Shapes.Path;
using RoundRectangle = Microsoft.Maui.Controls.Shapes.RoundRectangle;
using PathGeometryConverter = Microsoft.Maui.Controls.Shapes.PathGeometryConverter;
using Geometry = Microsoft.Maui.Controls.Shapes.Geometry;

namespace Trans_logi.Views.Financeiro;

public partial class FinanceiroPage : ContentPage
{
    private readonly IFinanceiroService _financeiroService;
    private readonly IViagemService _viagemService;
    private List<ViagemOpcao> _opcoesViagem = new();
    private TipoMovimentacao _tipoAtual = TipoMovimentacao.Despesa;
    private StatusTransacao _statusAtual = StatusTransacao.Pendente;
    private string? _caminhoComprovanteAtual;
    private string _filtroAtual = "todas";

    public FinanceiroPage() : this(
        IPlatformApplication.Current!.Services.GetRequiredService<IFinanceiroService>(),
        IPlatformApplication.Current!.Services.GetRequiredService<IViagemService>())
    {
    }

    public FinanceiroPage(IFinanceiroService financeiroService, IViagemService viagemService)
    {
        InitializeComponent();
        Motion.AttachPressFeedback(this);
        _financeiroService = financeiroService;
        _viagemService = viagemService;

        MovCategoria.ItemsSource = new List<string> { "Frete", "Combustível", "Pedágio", "Manutenção", "Salário", "Geral" };
        MovForma.ItemsSource = new List<string> { "Pix", "Boleto", "Transferência TED", "Cartão corporativo", "Dinheiro" };
        MovViagem.ItemsSource = new List<string> { "Nenhuma" };   // as viagens reais são carregadas em OnAppearing

        FinQtd.Text = "24";
        FinValor.Text = "3150";
        CalcularFinanciamento();

        DefinirTipo(TipoMovimentacao.Despesa);
        DefinirStatus(false);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!await Sessao.GarantirAcessoAsync("Financeiro"))
            return;

        _ = Motion.EnterPageAsync(this);

        try
        {
            await CarregarOpcoesViagemAsync();
            await CarregarDadosAsync();
        }
        catch (Exception ex)
        {
            Toast.Mostrar($"Erro ao carregar dados: {ex.Message}");
        }
    }

    public async Task CarregarDadosAsync()
    {
        try
        {
            // 1. Atualizar cards do motor financeiro
            var resumo = await _financeiroService.ObterResumoAsync();
            CardSaldoAtual.Text = Formato.Moeda(resumo.SaldoAtualRealizado);
            CardPrevisao.Text = $"Previsão com pendentes: {Formato.Moeda(resumo.SaldoPrevisto)}";
            CardPendenteReceber.Text = Formato.Moeda(resumo.TotalPendenteReceber);
            CardPendentePagar.Text = Formato.Moeda(resumo.TotalPendentePagar);

            // 2. Carregar movimentações com o filtro ativo
            StatusTransacao? statusFiltro = _filtroAtual switch
            {
                "pendente" => StatusTransacao.Pendente,
                "pago" => StatusTransacao.Pago,
                _ => null
            };

            var lista = await _financeiroService.ListarMovimentacoesAsync(statusFiltro);
            RenderizarMovimentacoes(lista);
        }
        catch (Exception ex)
        {
            Toast.Mostrar($"Erro ao carregar dados: {ex.Message}");
        }
    }

    private void RenderizarMovimentacoes(List<MovimentacaoFinanceira> movimentacoes)
    {
        ListaMov.Children.Clear();

        if (movimentacoes.Count == 0)
        {
            ListaMov.Children.Add(new Label
            {
                Text = "Nenhuma movimentação para o filtro selecionado.",
                FontSize = 12.5,
                TextColor = Color.FromArgb("#5B6470"),
                HorizontalOptions = LayoutOptions.Center,
                Margin = new Thickness(0, 24)
            });
            return;
        }

        foreach (var mov in movimentacoes)
        {
            var item = CriarItemMovimentacao(mov);
            Motion.AttachPressFeedback(item);
            ListaMov.Children.Add(item);
        }

        _ = Motion.StaggerAsync(ListaMov.Children.OfType<View>());
    }

    private Border CriarItemMovimentacao(MovimentacaoFinanceira mov)
    {
        var isPago = mov.Status == StatusTransacao.Pago;
        var isReceita = mov.Tipo == TipoMovimentacao.Receita;

        var container = new Border
        {
            StyleId = isPago ? "pago" : "pendente",
            StrokeThickness = 0,
            BackgroundColor = Colors.Transparent,
            Padding = 0
        };

        var stack = new VerticalStackLayout();

        var grid = new Grid
        {
            ColumnSpacing = 12,
            Padding = new Thickness(0, 11)
        };
        grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));

        // Ícone
        var iconeBox = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(9) },
            StrokeThickness = 0,
            BackgroundColor = Color.FromArgb("#EAEAE4"),
            WidthRequest = 36,
            HeightRequest = 36,
            VerticalOptions = LayoutOptions.Start
        };

        var iconePath = new MauiPath
        {
            Data = (Geometry)new PathGeometryConverter().ConvertFromInvariantString(
                isReceita 
                    ? "M 4 6 H 20 A 2 2 0 0 1 22 8 V 16 A 2 2 0 0 1 20 18 H 4 A 2 2 0 0 1 2 16 V 8 A 2 2 0 0 1 4 6 Z M 9 12 A 3 3 0 1 0 15 12 A 3 3 0 1 0 9 12 Z"
                    : "M 1 3 h 13 v 13 H 1 Z M 14 8 h 4 l 3 3 v 5 h -7 V 8 Z M 3.7 18.5 A 1.8 1.8 0 1 0 7.3 18.5 A 1.8 1.8 0 1 0 3.7 18.5 Z M 15.7 18.5 A 1.8 1.8 0 1 0 19.3 18.5 A 1.8 1.8 0 1 0 15.7 18.5 Z"),
            Aspect = Stretch.None,
            Stroke = Color.FromArgb("#1E2124"),
            StrokeThickness = 1.8,
            Scale = 0.7,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center
        };
        iconeBox.Content = iconePath;
        Grid.SetColumn(iconeBox, 0);
        grid.Children.Add(iconeBox);

        // Informações centrais
        var infoStack = new VerticalStackLayout { Spacing = 0 };
        infoStack.Children.Add(new Label
        {
            Text = mov.Descricao,
            FontSize = 13.5,
            TextColor = Color.FromArgb("#1E2124")
        });

        var subtitulo = $"{mov.Categoria} · {mov.FormaPagamento}";
        if (!string.IsNullOrWhiteSpace(mov.ViagemDescricao))
            subtitulo += $" · {mov.ViagemDescricao}";

        infoStack.Children.Add(new Label
        {
            Text = subtitulo,
            FontSize = 11.5,
            TextColor = Color.FromArgb("#5B6470"),
            Margin = new Thickness(0, 2, 0, 0)
        });

        // Tag de status
        var tagTexto = isPago 
            ? (isReceita ? "Recebido" : "Pago") 
            : $"Pendente{(mov.DataVencimento.HasValue ? $" · vence {mov.DataVencimento.Value:dd/MM}" : "")}";

        var tagBg = isPago ? Color.FromArgb("#E7F1EC") : Color.FromArgb("#FBF2DA");
        var tagCor = isPago ? Color.FromArgb("#2E7D5B") : Color.FromArgb("#8A6300");

        var tagBorder = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(10) },
            StrokeThickness = 0,
            BackgroundColor = tagBg,
            Padding = new Thickness(8, 2),
            HorizontalOptions = LayoutOptions.Start,
            Margin = new Thickness(0, 4, 0, 0),
            Content = new Label
            {
                Text = tagTexto,
                FontSize = 10,
                TextColor = tagCor
            }
        };
        infoStack.Children.Add(tagBorder);
        Grid.SetColumn(infoStack, 1);
        grid.Children.Add(infoStack);

        // Valor
        var prefixo = isReceita ? "+" : "-";
        var corValor = isReceita ? Color.FromArgb("#2E7D5B") : Color.FromArgb("#B23A2E");

        var valorLabel = new Label
        {
            Text = $"{prefixo}{Formato.Moeda(mov.Valor)}",
            FontSize = 13.5,
            FontAttributes = FontAttributes.Bold,
            TextColor = corValor,
            VerticalOptions = LayoutOptions.Center
        };
        Grid.SetColumn(valorLabel, 2);
        grid.Children.Add(valorLabel);

        stack.Children.Add(grid);
        stack.Children.Add(new BoxView { HeightRequest = 1, Color = Color.FromArgb("#E2E1D9") });

        // Ação rápida ao tocar em item pendente para liquidar
        if (!isPago)
        {
            var tapGesture = new TapGestureRecognizer();
            tapGesture.Tapped += async (s, e) =>
            {
                var confirmar = await DisplayAlert(
                    "Liquidar movimentação",
                    $"Deseja marcar '{mov.Descricao}' de {Formato.Moeda(mov.Valor)} como PAGA/RECEBIDA hoje?",
                    "Sim, liquidar",
                    "Cancelar");

                if (confirmar)
                {
                    await _financeiroService.LiquidarMovimentacaoAsync(mov.Id, DateTime.Today);
                    Toast.Mostrar("Movimentação liquidada com sucesso.");
                    await CarregarDadosAsync();
                }
            };
            container.GestureRecognizers.Add(tapGesture);
        }

        container.Content = stack;
        return container;
    }

    // ---------- filtros da lista ----------
    private async void OnChipTapped(object? sender, TappedEventArgs e)
    {
        _filtroAtual = e.Parameter as string ?? "todas";

        Chips.Aplicar(ChipTodas, ChipTodasLabel, _filtroAtual == "todas");
        Chips.Aplicar(ChipPendentes, ChipPendentesLabel, _filtroAtual == "pendente");
        Chips.Aplicar(ChipPagas, ChipPagasLabel, _filtroAtual == "pago");

        await CarregarDadosAsync();
    }

    // ---------- abrir / fechar painéis ----------
    private void OnFabTapped(object? sender, TappedEventArgs e)
    {
        Painel.Abrir(Overlay, PainelNovaMov, Height);
    }

    private void OnAbrirFinanciamento(object? sender, EventArgs e)
    {
        Painel.Abrir(Overlay, PainelFinanciamento, Height);
    }

    private void OnFecharPainel(object? sender, EventArgs e) => Painel.Fechar(Overlay);

    // US09: o seletor "Vincular à viagem" usa as viagens reais da empresa (as mais recentes primeiro).
    private async Task CarregarOpcoesViagemAsync()
    {
        try
        {
            _opcoesViagem = await _viagemService.ListarOpcoesAsync();

            var itens = new List<string> { "Nenhuma" };
            itens.AddRange(_opcoesViagem.Select(o => o.Texto));

            MovViagem.ItemsSource = itens;
            MovViagem.SelectedIndex = 0;
        }
        catch (Exception ex)
        {
            // Sem as viagens o formulário continua funcionando: o seletor fica só com "Nenhuma".
            System.Diagnostics.Debug.WriteLine($"[Financeiro] Não foi possível carregar as viagens: {ex.Message}");
        }
    }

    // Litros só aparecem para a categoria Combustível.
    private void OnCategoriaChanged(object? sender, EventArgs e)
    {
        var combustivel = MovCategoria.SelectedItem?.ToString() == "Combustível";
        MovLitrosBox.IsVisible = combustivel;

        if (!combustivel)
            MovLitros.Text = string.Empty;
    }

    private void OnFundoTapped(object? sender, TappedEventArgs e) => Painel.Fechar(Overlay);

    private async void OnExportar(object? sender, EventArgs e)
    {
        try
        {
            var movs = await _financeiroService.ListarMovimentacoesAsync();
            var csv = new StringBuilder();
            csv.AppendLine("Data;Tipo;Descricao;Categoria;FormaPagamento;Status;Valor;Comprovante");

            foreach (var m in movs)
            {
                var data = m.DataPagamento?.ToString("dd/MM/yyyy") ?? m.DataVencimento?.ToString("dd/MM/yyyy") ?? m.CriadoEm.ToString("dd/MM/yyyy");
                csv.AppendLine($"{data};{m.Tipo};\"{m.Descricao}\";{m.Categoria};{m.FormaPagamento};{m.Status};{m.Valor.ToString("F2", CultureInfo.InvariantCulture)};\"{m.ComprovanteCaminho}\"");
            }

            var caminhoArquivo = Path.Combine(FileSystem.AppDataDirectory, $"relatorio_financeiro_{DateTime.Today:yyyyMMdd}.csv");
            await File.WriteAllTextAsync(caminhoArquivo, csv.ToString(), Encoding.UTF8);

            Toast.Mostrar($"Relatório CSV exportado em: {Path.GetFileName(caminhoArquivo)}");
        }
        catch (Exception ex)
        {
            Toast.Mostrar($"Erro ao exportar relatório: {ex.Message}");
        }
    }

    // ---------- tipo de movimentação ----------
    private void OnTipoReceita(object? sender, EventArgs e) => DefinirTipo(TipoMovimentacao.Receita);

    private void OnTipoDespesa(object? sender, EventArgs e) => DefinirTipo(TipoMovimentacao.Despesa);

    private void DefinirTipo(TipoMovimentacao tipo)
    {
        _tipoAtual = tipo;
        Marcar(BtnTipoReceita, tipo == TipoMovimentacao.Receita);
        Marcar(BtnTipoDespesa, tipo == TipoMovimentacao.Despesa);
    }

    // ---------- status da movimentação ----------
    private void OnStatusPendente(object? sender, EventArgs e) => DefinirStatus(false);

    private void OnStatusPago(object? sender, EventArgs e) => DefinirStatus(true);

    private void DefinirStatus(bool pago)
    {
        _statusAtual = pago ? StatusTransacao.Pago : StatusTransacao.Pendente;
        Marcar(BtnStatusPendente, !pago);
        Marcar(BtnStatusPago, pago);
        CampoDataPag.IsVisible = pago;
    }

    private static void Marcar(Button botao, bool ligado)
    {
        botao.BackgroundColor = Color.FromArgb(ligado ? "#1E2124" : "#FFFFFF");
        botao.TextColor = ligado ? Colors.White : Color.FromArgb("#5B6470");
        botao.BorderColor = Color.FromArgb(ligado ? "#1E2124" : "#E2E1D9");
    }

    // ---------- anexo de comprovante ----------
    private async void OnAnexar(object? sender, TappedEventArgs e)
    {
        try
        {
            var acao = await DisplayActionSheet("Anexar comprovante", "Cancelar", null, "Tirar foto com a câmera", "Escolher da galeria");

            FileResult? arquivo = null;

            if (acao == "Tirar foto com a câmera")
            {
                if (MediaPicker.Default.IsCaptureSupported)
                {
                    arquivo = await MediaPicker.Default.CapturePhotoAsync();
                }
                else
                {
                    Toast.Mostrar("Câmera não suportada neste dispositivo.");
                    return;
                }
            }
            else if (acao == "Escolher da galeria")
            {
                arquivo = await MediaPicker.Default.PickPhotoAsync();
            }

            if (arquivo != null)
            {
                _caminhoComprovanteAtual = await _financeiroService.SalvarComprovanteAsync(arquivo);
                AnexoLabel.Text = Path.GetFileName(_caminhoComprovanteAtual);
                Toast.Mostrar("Comprovante anexado.");
            }
        }
        catch (Exception)
        {
            Toast.Mostrar("Não foi possível acessar a câmera ou galeria.");
        }
    }

    // ---------- salvar movimentação ----------
    private async void OnSalvarMov(object? sender, EventArgs e)
    {
        if (!Formato.TentarDecimal(MovValor.Text, out var valor))
        {
            MovValorErroTexto.Text = "Informe um valor numérico válido.";
            MovValorErro.IsVisible = true;
            return;
        }

        if (valor <= 0)
        {
            MovValorErroTexto.Text = "O valor deve ser maior que zero.";
            MovValorErro.IsVisible = true;
            return;
        }

        if (string.IsNullOrWhiteSpace(MovDescricao.Text))
        {
            MovValorErroTexto.Text = "A descrição da movimentação é obrigatória.";
            MovValorErro.IsVisible = true;
            return;
        }

        MovValorErro.IsVisible = false;

        var categoria = MovCategoria.SelectedItem?.ToString() ?? "Geral";
        var forma = MovForma.SelectedItem?.ToString() ?? "Pix";
        var indiceViagem = MovViagem.SelectedIndex;
        var viagem = indiceViagem > 0 && indiceViagem <= _opcoesViagem.Count
            ? _opcoesViagem[indiceViagem - 1]
            : null;

        decimal? litros = null;
        if (MovLitrosBox.IsVisible && !string.IsNullOrWhiteSpace(MovLitros.Text))
        {
            if (!Formato.TentarDecimal(MovLitros.Text, out var litrosNumero) || litrosNumero <= 0)
            {
                MovValorErroTexto.Text = "Informe os litros abastecidos (maior que zero).";
                MovValorErro.IsVisible = true;
                return;
            }

            litros = litrosNumero;
        }

        var mov = new MovimentacaoFinanceira
        {
            Tipo = _tipoAtual,
            Valor = valor,
            Descricao = MovDescricao.Text.Trim(),
            Categoria = categoria,
            FormaPagamento = forma,
            Status = _statusAtual,
            DataVencimento = _statusAtual == StatusTransacao.Pendente ? (MovVencimento.Date ?? DateTime.Today) : null,
            DataPagamento = _statusAtual == StatusTransacao.Pago ? (MovDataPag.Date ?? DateTime.Today) : null,
            ViagemDescricao = viagem?.Texto,
            ViagemId = viagem?.Id,
            Litros = litros,
            ComprovanteCaminho = _caminhoComprovanteAtual
        };

        try
        {
            await _financeiroService.RegistrarMovimentacaoAsync(mov);
            Painel.Fechar(Overlay);
            Toast.Mostrar("Movimentação salva com sucesso.");
            LimparMov();
            await CarregarDadosAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Financeiro] Falha ao salvar movimentação: {ex}");
            Toast.Mostrar("Não foi possível salvar. Verifique a conexão e as permissões e tente de novo.");
        }
    }

    private void LimparMov()
    {
        MovValor.Text = string.Empty;
        MovDescricao.Text = string.Empty;
        MovCategoria.SelectedIndex = 0;
        MovForma.SelectedIndex = 0;
        MovViagem.SelectedIndex = 0;
        MovLitros.Text = string.Empty;
        MovLitrosBox.IsVisible = false;
        MovValorErro.IsVisible = false;
        AnexoLabel.Text = "Anexar comprovante (câmera ou galeria)";
        _caminhoComprovanteAtual = null;
        DefinirTipo(TipoMovimentacao.Despesa);
        DefinirStatus(false);
    }

    // ---------- financiamento / parcelamento com rollback ----------
    private void OnFinCalc(object? sender, TextChangedEventArgs e) => CalcularFinanciamento();

    private void CalcularFinanciamento()
    {
        Formato.TentarDecimal(FinQtd.Text, out var qtd);
        Formato.TentarDecimal(FinValor.Text, out var valor);
        FinTotal.Text = Formato.Moeda(qtd * valor);
    }

    private async void OnGerarParcelas(object? sender, EventArgs e)
    {
        if (!Formato.TentarDecimal(FinQtd.Text, out var qtdDecimal) || (int)qtdDecimal <= 0)
        {
            Toast.Mostrar("Informe uma quantidade válida de parcelas.");
            return;
        }

        if (!Formato.TentarDecimal(FinValor.Text, out var valorParcela) || valorParcela <= 0)
        {
            Toast.Mostrar("Informe um valor de parcela válido.");
            return;
        }

        if (string.IsNullOrWhiteSpace(FinDescricao.Text))
        {
            Toast.Mostrar("Informe a descrição do financiamento.");
            return;
        }

        decimal? quitacao = null;
        if (Formato.TentarDecimal(FinQuitacao.Text, out var valorQuitacao) && valorQuitacao > 0)
        {
            quitacao = valorQuitacao;
        }

        var divida = new DividaFinanciamento
        {
            Descricao = FinDescricao.Text.Trim(),
            QuantidadeParcelas = (int)qtdDecimal,
            ValorParcela = valorParcela,
            ValorQuitacaoAntecipada = quitacao,
            DataPrimeiroVencimento = FinVencimento.Date ?? DateTime.Today
        };

        try
        {
            // Protegido por transação atômica (Rollback) no FinanceiroService
            await _financeiroService.RegistrarDividaComParcelasAsync(divida);

            Painel.Fechar(Overlay);
            Toast.Mostrar($"{divida.QuantidadeParcelas} parcelas geradas com status Pendente.");
            await CarregarDadosAsync();
        }
        catch (Exception ex)
        {
            Toast.Mostrar($"Erro ao gerar financiamento (operação revertida): {ex.Message}");
        }
    }
}
