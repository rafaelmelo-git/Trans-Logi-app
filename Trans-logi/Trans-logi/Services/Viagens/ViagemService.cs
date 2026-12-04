using System.Text.RegularExpressions;
using Trans_logi.Data;
using Trans_logi.Models;

namespace Trans_logi.Services.Viagens;

// Erro com mensagem pronta para mostrar ao usuário (vinda das regras do banco).
public class ViagemException : Exception
{
    public ViagemException(string mensagem) : base(mensagem)
    {
    }
}

public class ViagemService : IViagemService
{
    private readonly Supabase.Client _supabase;

    public ViagemService(Supabase.Client supabase)
    {
        _supabase = supabase;
    }

    public async Task<List<Viagem>> ListarAsync()
    {
        var resposta = await _supabase.From<ViagemRow>().Get();

        return resposta.Models
            .Select(r => r.ToDomain())
            .OrderByDescending(v => v.DataInicio)
            .ToList();
    }

    public async Task<List<Rota>> ListarRotasAsync()
    {
        var resposta = await _supabase.From<RotaRow>().Get();

        return resposta.Models
            .Select(r => r.ToDomain())
            .OrderBy(r => r.Origem)
            .ThenBy(r => r.Destino)
            .ToList();
    }

    public async Task<Rota> CadastrarRotaAsync(Rota rota)
    {
        try
        {
            var resposta = await _supabase.From<RotaRow>().Insert(RotaRow.From(rota));
            return resposta.Models.FirstOrDefault()?.ToDomain() ?? rota;
        }
        catch (Exception ex) when (ex.Message.Contains("23505") ||
                                   ex.Message.Contains("duplicate key", StringComparison.OrdinalIgnoreCase))
        {
            throw new ViagemException("Essa rota já está cadastrada.");
        }
    }

    public async Task<List<Motorista>> ListarMotoristasAsync()
    {
        var resposta = await _supabase.From<MotoristaRow>().Get();

        return resposta.Models
            .Select(r => r.ToDomain())
            .OrderBy(m => m.Nome)
            .ToList();
    }

    public async Task<List<ResumoViagem>> ListarResumosAsync()
    {
        var resposta = await _supabase.From<ResumoViagemRow>().Get();
        return resposta.Models.Select(r => r.ToDomain()).ToList();
    }

    public async Task AbrirAsync(long veiculoId, long motoristaId, long rotaId, decimal kmInicial)
    {
        try
        {
            await _supabase.Rpc("abrir_viagem", new Dictionary<string, object?>
            {
                ["p_veiculo_id"] = veiculoId,
                ["p_motorista_id"] = motoristaId,
                ["p_rota_id"] = rotaId,
                ["p_km_inicial"] = kmInicial
            });
        }
        catch (Exception ex)
        {
            throw Traduzir(ex);
        }
    }

    public async Task FecharAsync(long viagemId, decimal kmFinal)
    {
        try
        {
            await _supabase.Rpc("fechar_viagem", new Dictionary<string, object?>
            {
                ["p_viagem_id"] = viagemId,
                ["p_km_final"] = kmFinal
            });
        }
        catch (Exception ex)
        {
            throw Traduzir(ex);
        }
    }

    public async Task<List<ViagemOpcao>> ListarOpcoesAsync()
    {
        var viagens = (await ListarAsync()).Take(100).ToList();

        var respostaVeiculos = await _supabase.From<VeiculoRow>().Get();
        var placas = respostaVeiculos.Models
            .GroupBy(v => v.Id)
            .ToDictionary(g => g.Key, g => g.First().Placa);

        return viagens
            .Select(v =>
            {
                placas.TryGetValue(v.VeiculoId, out var placa);
                var partes = new List<string> { v.Trecho };
                if (!string.IsNullOrWhiteSpace(placa)) partes.Add(placa);
                partes.Add(v.DataInicio.ToString("dd/MM"));
                return new ViagemOpcao(v.Id, string.Join(" · ", partes));
            })
            .ToList();
    }

    // As funções do banco devolvem frases em português ({"message":"O hodômetro final deve ser..."}).
    // Aqui a frase é extraída para ser mostrada ao usuário.
    private static Exception Traduzir(Exception ex)
    {
        var correspondencia = Regex.Match(ex.Message, "\"message\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
        if (!correspondencia.Success)
            return ex;

        var mensagem = Regex.Unescape(correspondencia.Groups[1].Value);

        // Mensagens técnicas do próprio Postgres/PostgREST não servem para o usuário.
        if (mensagem.Contains("schema cache", StringComparison.OrdinalIgnoreCase) ||
            mensagem.Contains("permission denied", StringComparison.OrdinalIgnoreCase) ||
            mensagem.Contains("row-level security", StringComparison.OrdinalIgnoreCase))
        {
            return ex;
        }

        return new ViagemException(mensagem);
    }
}
