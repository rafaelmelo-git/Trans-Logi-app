using Microsoft.Maui.Storage;
using Telas.Controles;
using Telas.Servicos;

namespace Telas.Paginas;

public partial class FinanceiroPage : ContentPage
{
    public FinanceiroPage()
    {
        InitializeComponent();

        MovCategoria.ItemsSource = new List<string> { "Frete", "Combustível", "Pedágio", "Manutenção", "Salário" };
        MovForma.ItemsSource = new List<string> { "Pix", "Boleto", "Transferência TED", "Cartão corporativo" };
        MovViagem.ItemsSource = new List<string> { "Nenhuma", "Belo Horizonte → São Paulo", "Uberlândia → Rio de Janeiro" };
        LimparMov();

        FinQtd.Text = "24";
        FinValor.Text = "3150";
        CalcularFinanciamento();
    }

    // ---------- filtros da lista ----------
    private void OnChipTapped(object? sender, TappedEventArgs e)
    {
        var filtro = e.Parameter as string ?? "todas";

        Chips.Aplicar(ChipTodas, ChipTodasLabel, filtro == "todas");
        Chips.Aplicar(ChipPendentes, ChipPendentesLabel, filtro == "pendente");
        Chips.Aplicar(ChipPagas, ChipPagasLabel, filtro == "pago");

        foreach (var item in ListaMov.Children)
        {
            if (item is Border b)
                b.IsVisible = filtro == "todas" || b.StyleId == filtro;
        }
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

    private void OnFundoTapped(object? sender, TappedEventArgs e) => Painel.Fechar(Overlay);

    private void OnExportar(object? sender, EventArgs e)
    {
        Toast.Mostrar("Relatório do mês exportado em CSV — pronto para compartilhar.");
    }

    // ---------- nova movimentação ----------
    private void OnStatusPendente(object? sender, EventArgs e) => DefinirStatus(false);

    private void OnStatusPago(object? sender, EventArgs e) => DefinirStatus(true);

    private void DefinirStatus(bool pago)
    {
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

    private async void OnAnexar(object? sender, TappedEventArgs e)
    {
        try
        {
            var arquivo = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = "Anexar comprovante",
                FileTypes = FilePickerFileType.Images
            });

            if (arquivo != null)
                AnexoLabel.Text = arquivo.FileName;
        }
        catch (Exception)
        {
            Toast.Mostrar("Não foi possível abrir o seletor de arquivos.");
        }
    }

    private void OnSalvarMov(object? sender, EventArgs e)
    {
        if (!Formato.TentarNumero(MovValor.Text, out var valor))
        {
            MovValorErroTexto.Text = "Informe um valor válido.";
            MovValorErro.IsVisible = true;
            return;
        }

        if (valor < 0)
        {
            MovValorErroTexto.Text = "O valor não pode ser negativo.";
            MovValorErro.IsVisible = true;
            return;
        }

        MovValorErro.IsVisible = false;
        Painel.Fechar(Overlay);
        Toast.Mostrar("Movimentação salva no fluxo de caixa.");
        LimparMov();
    }

    private void LimparMov()
    {
        MovValor.Text = string.Empty;
        MovDescricao.Text = string.Empty;
        MovCategoria.SelectedIndex = 0;
        MovForma.SelectedIndex = 0;
        MovViagem.SelectedIndex = 0;
        MovValorErro.IsVisible = false;
        AnexoLabel.Text = "Anexar comprovante (câmera ou galeria)";
        DefinirStatus(false);
    }

    // ---------- financiamento ----------
    private void OnFinCalc(object? sender, TextChangedEventArgs e) => CalcularFinanciamento();

    private void CalcularFinanciamento()
    {
        Formato.TentarNumero(FinQtd.Text, out var qtd);
        Formato.TentarNumero(FinValor.Text, out var valor);
        FinTotal.Text = Formato.Moeda(qtd * valor);
    }

    private void OnGerarParcelas(object? sender, EventArgs e)
    {
        Formato.TentarNumero(FinQtd.Text, out var qtd);
        Painel.Fechar(Overlay);
        Toast.Mostrar($"{(int)qtd} parcelas geradas no fluxo de caixa, com status Pendente.");
    }
}
