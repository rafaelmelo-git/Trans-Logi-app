using Trans_logi.Data;
using Trans_logi.Models;

namespace Trans_logi.Services.Frota;

public class VeiculoDuplicadoException : Exception
{
    public VeiculoDuplicadoException() : base("Já existe um veículo com esta placa.") { }
}

// Só conversa com o Supabase. Regra de negócio e validação ficam no FrotaController.
// Quem protege os dados de verdade é o banco (RLS + índice único da placa): veja sql/03_schema_frota.sql.
public class FrotaService : IFrotaService
{
    private readonly Supabase.Client _supabase;

    public FrotaService(Supabase.Client supabase)
    {
        _supabase = supabase;
    }

    public async Task<List<Veiculo>> ListarAsync()
    {
        var resposta = await _supabase.From<VeiculoRow>().Get();

        return resposta.Models
            .Select(r => r.ToDomain())
            .OrderByDescending(v => v.CriadoEm ?? DateTime.MinValue)
            .ToList();
    }

    public async Task<bool> ExistePlacaAsync(string placa)
    {
        var resposta = await _supabase.From<VeiculoRow>()
            .Where(x => x.Placa == placa)
            .Get();

        return resposta.Models.Count > 0;
    }

    public async Task<Veiculo> CadastrarAsync(Veiculo veiculo)
    {
        try
        {
            var resposta = await _supabase.From<VeiculoRow>().Insert(VeiculoRow.From(veiculo));
            return resposta.Models.FirstOrDefault()?.ToDomain() ?? veiculo;
        }
        catch (Exception ex) when (ex.Message.Contains("23505") || ex.Message.Contains("duplicate key", StringComparison.OrdinalIgnoreCase))
        {
            // 23505 = unique_violation do Postgres. Cobre duas pessoas cadastrando a mesma placa ao mesmo tempo.
            throw new VeiculoDuplicadoException();
        }
    }
}
