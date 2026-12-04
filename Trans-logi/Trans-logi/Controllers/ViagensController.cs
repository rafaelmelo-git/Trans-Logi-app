using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using Trans_logi.Helpers;
using Trans_logi.Models;
using Trans_logi.Services.Auth;
using Trans_logi.Services.Frota;
using Trans_logi.Services.Viagens;

namespace Trans_logi.Controllers;

public record ResultadoViagem(bool Sucesso, string Mensagem)
{
    public static ResultadoViagem Ok(string mensagem = "") => new(true, mensagem);
    public static ResultadoViagem Erro(string mensagem) => new(false, mensagem);
}

// Mesmo padrão do FrotaController: a tela só chama o controller; as regras e a conversão em cards ficam aqui.
public class ViagensController
{
    private readonly IViagemService _viagens;
    private readonly IFrotaService _frota;
    private readonly IAuthService _auth;

    private List<Viagem> _lista = new();
    private List<Veiculo> _veiculos = new();
    private List<Rota> _rotas = new();
    private List<Motorista> _motoristas = new();
    private Dictionary<long, ResumoViagem> _resumos = new();

    public ViagensController(IViagemService viagens, IFrotaService frota, IAuthService auth)
    {
        _viagens = viagens;
        _frota = frota;
        _auth = auth;
    }

    public bool EhOperador => Sessao.PerfilAtual == Perfil.Operador;

    // US07: só administrador e gestor de frota cadastram rotas.
    public bool PodeGerenciarRotas => Sessao.PerfilAtual is Perfil.Administrador or Perfil.GestorFrota;

    public IReadOnlyList<Veiculo> VeiculosDisponiveis =>
        _veiculos.Where(v => v.Status == StatusVeiculo.Disponivel).OrderBy(v => v.Placa).ToList();

    public IReadOnlyList<Rota> Rotas => _rotas;

    // O Operador só pode abrir viagem em nome dele; a gestão escolhe entre os motoristas ativos.
    public IReadOnlyList<Motorista> MotoristasParaAbrir
    {
        get
        {
            var ativos = _motoristas.Where(m => m.Ativo);

            if (!EhOperador)
                return ativos.OrderBy(m => m.Nome).ToList();

            var meuId = _auth.UsuarioAtual?.Id;
            return ativos.Where(m => meuId != null && m.UsuarioId == meuId).ToList();
        }
    }

    public IReadOnlyList<Viagem> EmAndamento =>
        _lista.Where(v => v.Status == StatusViagem.EmAndamento).ToList();

    // ---------------------------------------------------------------- carga

    public async Task CarregarAsync()
    {
        var tViagens = _viagens.ListarAsync();
        var tVeiculos = _frota.ListarAsync();
        var tRotas = _viagens.ListarRotasAsync();
        var tMotoristas = _viagens.ListarMotoristasAsync();

        await Task.WhenAll(tViagens, tVeiculos, tRotas, tMotoristas);

        _lista = tViagens.Result;
        _veiculos = tVeiculos.Result;
        _rotas = tRotas.Result;
        _motoristas = tMotoristas.Result;

        // O resultado financeiro é um extra: se falhar (ou o perfil não puder ver), a lista continua funcionando.
        try
        {
            _resumos = (await _viagens.ListarResumosAsync())
                .GroupBy(r => r.ViagemId)
                .ToDictionary(g => g.Key, g => g.First());
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Viagens] Resumo indisponível: {ex.Message}");
            _resumos = new Dictionary<long, ResumoViagem>();
        }
    }

    // ---------------------------------------------------------------- lista

    public List<ViagemCard> Filtrar(string filtro)
    {
        IEnumerable<Viagem> lista = filtro switch
        {
            "andamento" => _lista.Where(v => v.Status == StatusViagem.EmAndamento),
            "concluida" => _lista.Where(v => v.Status == StatusViagem.Concluida),
            _ => _lista
        };

        return lista.Select(ParaCard).ToList();
    }

    private ViagemCard ParaCard(Viagem v)
    {
        var veiculo = _veiculos.FirstOrDefault(x => x.Id == v.VeiculoId);
        var motorista = _motoristas.FirstOrDefault(x => x.Id == v.MotoristaId);

        var quem = new List<string>();
        if (veiculo is not null) quem.Add($"{veiculo.Marca} {veiculo.Modelo} — {veiculo.Placa}".Trim());
        if (motorista is not null) quem.Add(motorista.Nome);

        var inicio = v.DataInicio.ToString("dd/MM HH:mm", Formato.PtBr);
        var linha2 = v.Status == StatusViagem.EmAndamento
            ? $"Início {inicio} · hodômetro inicial {Km(v.KmInicial)} km"
            : $"{inicio} · {Km(v.KmRodados ?? 0)} km rodados";

        var detalhe = quem.Count > 0 ? string.Join(" · ", quem) + "\n" + linha2 : linha2;

        var (textoStatus, fundo, texto) = v.Status == StatusViagem.EmAndamento
            ? ("Em andamento", "#FBF2DA", "#8A6300")
            : ("Concluída", "#E7F1EC", "#2E7D5B");

        // US10: resultado, custo por km e consumo (só aparece para quem pode ver e se houver lançamentos).
        var resultado = string.Empty;
        var temResultado = false;
        var corResultado = Color.FromArgb("#5B6470");

        if (v.Status == StatusViagem.Concluida &&
            _resumos.TryGetValue(v.Id, out var r) &&
            (r.Receitas > 0 || r.Despesas > 0))
        {
            var partes = new List<string> { $"Resultado {Formato.Moeda(r.Resultado)}" };

            if (r.CustoPorKm is > 0)
                partes.Add($"{Formato.Moeda(r.CustoPorKm.Value)}/km");

            if (r.ConsumoKmPorLitro is > 0)
                partes.Add($"{r.ConsumoKmPorLitro.Value.ToString("0.0", Formato.PtBr)} km/l");

            resultado = string.Join(" · ", partes);
            temResultado = true;
            corResultado = Color.FromArgb(r.Resultado >= 0 ? "#2E7D5B" : "#B23A2E");
        }

        return new ViagemCard(
            v.Id,
            v.Trecho,
            detalhe,
            textoStatus,
            Color.FromArgb(fundo),
            Color.FromArgb(texto),
            resultado,
            temResultado,
            corResultado);
    }

    // ---------------------------------------------------------------- abrir viagem

    public async Task<ResultadoViagem> AbrirAsync(Veiculo? veiculo, Rota? rota, Motorista? motorista, string? kmInicialTexto)
    {
        if (veiculo is null)
            return ResultadoViagem.Erro("Escolha o veículo.");

        if (rota is null)
            return ResultadoViagem.Erro("Escolha a rota.");

        if (motorista is null)
        {
            return ResultadoViagem.Erro(EhOperador
                ? "Seu usuário ainda não está vinculado a um motorista. Peça ao administrador para aprovar o seu acesso de novo."
                : "Escolha o motorista.");
        }

        if (!TentarKm(kmInicialTexto, out var kmInicial) || kmInicial < 0)
            return ResultadoViagem.Erro("Informe o hodômetro inicial em km.");

        if (kmInicial < veiculo.HodometroKm)
        {
            return ResultadoViagem.Erro(
                $"O hodômetro inicial não pode ser menor que o último registrado do veículo ({Km(veiculo.HodometroKm)} km).");
        }

        try
        {
            await _viagens.AbrirAsync(veiculo.Id, motorista.Id, rota.Id, kmInicial);
        }
        catch (ViagemException ex)
        {
            return ResultadoViagem.Erro(ex.Message);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Viagens] Falha ao abrir: {ex}");
            return ResultadoViagem.Erro("Não foi possível abrir a viagem. Verifique a conexão e tente de novo.");
        }

        await RecarregarSemFalharAsync();
        return ResultadoViagem.Ok("Viagem aberta.");
    }

    // ---------------------------------------------------------------- fechar viagem

    // US08 (validação crítica): o hodômetro final precisa ser MAIOR que o inicial. Usado também ao digitar.
    public static bool ValidarKmFinal(Viagem? viagem, string? texto, out decimal kmRodados)
    {
        kmRodados = 0;

        if (viagem is null || !TentarKm(texto, out var kmFinal))
            return false;

        if (kmFinal <= viagem.KmInicial)
            return false;

        kmRodados = kmFinal - viagem.KmInicial;
        return true;
    }

    public async Task<ResultadoViagem> FecharAsync(Viagem? viagem, string? kmFinalTexto)
    {
        if (viagem is null)
            return ResultadoViagem.Erro("Escolha a viagem que será fechada.");

        if (!TentarKm(kmFinalTexto, out var kmFinal))
            return ResultadoViagem.Erro("Informe o hodômetro final em km.");

        if (kmFinal <= viagem.KmInicial)
        {
            return ResultadoViagem.Erro(
                $"O hodômetro final deve ser maior que o inicial ({Km(viagem.KmInicial)} km).");
        }

        try
        {
            await _viagens.FecharAsync(viagem.Id, kmFinal);
        }
        catch (ViagemException ex)
        {
            return ResultadoViagem.Erro(ex.Message);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Viagens] Falha ao fechar: {ex}");
            return ResultadoViagem.Erro("Não foi possível fechar a viagem. Verifique a conexão e tente de novo.");
        }

        await RecarregarSemFalharAsync();
        return ResultadoViagem.Ok($"Viagem concluída: {Km(kmFinal - viagem.KmInicial)} km rodados.");
    }

    // ---------------------------------------------------------------- rotas (US07)

    public async Task<ResultadoViagem> CadastrarRotaAsync(string? origem, string? destino, string? distanciaTexto)
    {
        origem = origem?.Trim();
        destino = destino?.Trim();

        if (string.IsNullOrWhiteSpace(origem))
            return ResultadoViagem.Erro("Informe a origem (cidade/UF).");

        if (string.IsNullOrWhiteSpace(destino))
            return ResultadoViagem.Erro("Informe o destino (cidade/UF).");

        if (origem.Length > 80 || destino.Length > 80)
            return ResultadoViagem.Erro("Origem e destino aceitam até 80 caracteres.");

        decimal? distancia = null;
        if (!string.IsNullOrWhiteSpace(distanciaTexto))
        {
            if (!TentarKm(distanciaTexto, out var km) || km <= 0)
                return ResultadoViagem.Erro("A distância estimada precisa ser um número maior que zero.");

            distancia = km;
        }

        try
        {
            await _viagens.CadastrarRotaAsync(new Rota { Origem = origem, Destino = destino, DistanciaKm = distancia });
            _rotas = await _viagens.ListarRotasAsync();
        }
        catch (ViagemException ex)
        {
            return ResultadoViagem.Erro(ex.Message);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Viagens] Falha ao cadastrar rota: {ex}");
            return ResultadoViagem.Erro("Não foi possível cadastrar a rota. Verifique a conexão e as permissões.");
        }

        return ResultadoViagem.Ok("Rota cadastrada.");
    }

    // ---------------------------------------------------------------- utilidades

    private async Task RecarregarSemFalharAsync()
    {
        try
        {
            await CarregarAsync();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Viagens] Falha ao recarregar: {ex.Message}");
        }
    }

    // Quilometragem: aceita "189410", "189410,5" e também "189.410" (ponto como separador de milhar).
    // O Formato.TentarDecimal sozinho leria "189.410" como 189,41.
    public static bool TentarKm(string? texto, out decimal valor)
    {
        valor = 0;
        if (string.IsNullOrWhiteSpace(texto))
            return false;

        var limpo = texto.Trim();

        if (Regex.IsMatch(limpo, @"^\d{1,3}(\.\d{3})+(,\d+)?$"))
            limpo = limpo.Replace(".", string.Empty);

        return Formato.TentarDecimal(limpo, out valor);
    }

    public static string Km(decimal valor) =>
        valor.ToString("N0", CultureInfo.GetCultureInfo("pt-BR"));
}
