namespace Trans_logi.Models;

public class Motorista
{
    public long Id { get; set; }
    public string Nome { get; set; } = string.Empty;

    // Preenchido quando o motorista também é um usuário do app (perfil Operador).
    public Guid? UsuarioId { get; set; }

    public bool Ativo { get; set; } = true;
}
