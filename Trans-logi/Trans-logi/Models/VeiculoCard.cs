namespace Trans_logi.Models;

// O que a tela precisa para desenhar uma linha da lista de frota. O Controller monta isto a partir do
// Veiculo, assim o XAML só faz binding e não decide texto nem cor de status.
public record VeiculoCard(
    long Id,
    string Titulo,
    string Detalhe,
    string StatusTexto,
    Color CorFundo,
    Color CorTexto
);
