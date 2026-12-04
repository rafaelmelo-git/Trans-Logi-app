namespace Trans_logi.Models;

// O que a tela de Viagens precisa para desenhar uma linha (mesmo padrão do VeiculoCard).
public record ViagemCard(
    long Id,
    string Titulo,
    string Detalhe,
    string StatusTexto,
    Color CorFundo,
    Color CorTexto,
    string Resultado,
    bool TemResultado,
    Color CorResultado);
