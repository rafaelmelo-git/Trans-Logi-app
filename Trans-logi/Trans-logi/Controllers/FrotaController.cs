using System.Diagnostics;
using System.Text.RegularExpressions;
using Trans_logi.Helpers;
using Trans_logi.Models;
using Trans_logi.Services.Frota;

namespace Trans_logi.Controllers;

public enum CampoVeiculo { Nenhum, Placa, Marca, Modelo, Ano, Capacidade, Geral }

public record ResultadoCadastro(bool Sucesso, CampoVeiculo Campo = CampoVeiculo.Nenhum, string Mensagem = "")
{
    public static ResultadoCadastro Ok() => new(true);
    public static ResultadoCadastro Erro(CampoVeiculo campo, string mensagem) => new(false, campo, mensagem);
}

// "C" do MVC da tela de Frota: recebe o que a View digitou/tocou, valida, chama o Service (Model/dados)
// e devolve à View algo pronto para desenhar. Não conhece nenhum controle de tela.
public class FrotaController
{
    private const int AnoMinimo = 1980;
    private const decimal CapacidadeMaximaToneladas = 100m;
    private const int TamanhoMaximoTexto = 40;

    // Placa antiga (ABC1234) e Mercosul (ABC1D23).
    private static readonly Regex PlacaAntiga = new(@"^[A-Z]{3}\d{4}$", RegexOptions.Compiled);
    private static readonly Regex PlacaMercosul = new(@"^[A-Z]{3}\d[A-Z]\d{2}$", RegexOptions.Compiled);

    private readonly IFrotaService _frota;
    private List<Veiculo> _veiculos = new();

    public FrotaController(IFrotaService frota)
    {
        _frota = frota;
    }

    // Busca a frota no banco. Os filtros trabalham em cima desta lista, sem nova ida ao Supabase.
    public async Task CarregarAsync()
    {
        _veiculos = await _frota.ListarAsync();
    }

    // filtro: "todos" | "disponivel" | "andamento" (mesmas chaves dos chips da tela).
    public List<VeiculoCard> Filtrar(string filtro)
    {
        IEnumerable<Veiculo> lista = filtro switch
        {
            "disponivel" => _veiculos.Where(v => v.Status == StatusVeiculo.Disponivel),
            "andamento" => _veiculos.Where(v => v.Status == StatusVeiculo.EmViagem),
            _ => _veiculos
        };

        return lista.Select(ParaCard).ToList();
    }

    public async Task<ResultadoCadastro> CadastrarAsync(
        string? placa, string? marca, string? modelo, string? ano, string? capacidade)
    {
        var placaNormal = NormalizarPlaca(placa);
        if (placaNormal.Length == 0)
            return ResultadoCadastro.Erro(CampoVeiculo.Placa, "Informe a placa do veículo.");

        if (!PlacaAntiga.IsMatch(placaNormal) && !PlacaMercosul.IsMatch(placaNormal))
            return ResultadoCadastro.Erro(CampoVeiculo.Placa, "Placa inválida. Use o formato ABC1D23 ou ABC1234.");

        var marcaTexto = (marca ?? string.Empty).Trim();
        if (marcaTexto.Length == 0 || marcaTexto.Length > TamanhoMaximoTexto)
            return ResultadoCadastro.Erro(CampoVeiculo.Marca, "Informe a marca do veículo.");

        var modeloTexto = (modelo ?? string.Empty).Trim();
        if (modeloTexto.Length == 0 || modeloTexto.Length > TamanhoMaximoTexto)
            return ResultadoCadastro.Erro(CampoVeiculo.Modelo, "Informe o modelo do veículo.");

        var anoMaximo = DateTime.Today.Year + 1;
        if (!int.TryParse((ano ?? string.Empty).Trim(), out var anoNumero) || anoNumero < AnoMinimo || anoNumero > anoMaximo)
            return ResultadoCadastro.Erro(CampoVeiculo.Ano, $"Informe um ano entre {AnoMinimo} e {anoMaximo}.");

        if (!Formato.TentarDecimal(capacidade, out var capacidadeNumero)
            || capacidadeNumero <= 0 || capacidadeNumero > CapacidadeMaximaToneladas)
            return ResultadoCadastro.Erro(CampoVeiculo.Capacidade, "Informe a capacidade em toneladas (maior que zero).");

        try
        {
            if (await _frota.ExistePlacaAsync(placaNormal))
                return ResultadoCadastro.Erro(CampoVeiculo.Placa, "Já existe um veículo com esta placa.");

            var salvo = await _frota.CadastrarAsync(new Veiculo
            {
                Placa = placaNormal,
                Marca = marcaTexto,
                Modelo = modeloTexto,
                Ano = anoNumero,
                CapacidadeToneladas = capacidadeNumero,
                Status = StatusVeiculo.Disponivel
            });

            _veiculos.Insert(0, salvo);
            return ResultadoCadastro.Ok();
        }
        catch (VeiculoDuplicadoException)
        {
            return ResultadoCadastro.Erro(CampoVeiculo.Placa, "Já existe um veículo com esta placa.");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frota] Falha ao cadastrar veículo: {ex}");
            return ResultadoCadastro.Erro(CampoVeiculo.Geral,
                "Não foi possível salvar o veículo. Verifique a conexão e as permissões e tente de novo.");
        }
    }

    public static string NormalizarPlaca(string? placa) =>
        new string((placa ?? string.Empty).Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();

    // As cores são as mesmas que estavam fixas no XAML (manutenção / em viagem / disponível).
    private static VeiculoCard ParaCard(Veiculo v)
    {
        var (texto, fundo, letra) = v.Status switch
        {
            StatusVeiculo.Manutencao => ("Em manutenção", "#F7E9E7", "#B23A2E"),
            StatusVeiculo.EmViagem => ("Em viagem", "#FBF2DA", "#8A6300"),
            _ => ("Disponível", "#E7F1EC", "#2E7D5B")
        };

        var km = v.HodometroKm.ToString("N0", Formato.PtBr);
        var detalhe = v.CapacidadeToneladas > 0
            ? $"{v.CapacidadeToneladas.ToString("0.##", Formato.PtBr)} t · {km} km rodados"
            : $"{km} km rodados";

        return new VeiculoCard(
            v.Id,
            $"{v.Marca} {v.Modelo} — {v.Placa}",
            detalhe,
            texto,
            Color.FromArgb(fundo),
            Color.FromArgb(letra));
    }
}
