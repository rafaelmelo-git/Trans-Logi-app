using Trans_logi.Models;

namespace Trans_logi.Services.Frota;

public interface IFrotaService
{
    // Mais recentes primeiro.
    Task<List<Veiculo>> ListarAsync();

    Task<bool> ExistePlacaAsync(string placa);

    // Lança VeiculoDuplicadoException se o banco recusar a placa por já existir (US06).
    Task<Veiculo> CadastrarAsync(Veiculo veiculo);
}
