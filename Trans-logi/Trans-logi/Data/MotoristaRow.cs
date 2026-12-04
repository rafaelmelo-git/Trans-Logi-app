using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;
using Trans_logi.Models;

namespace Trans_logi.Data;

// Tabela "Motorista" (com M maiúsculo: o nome precisa ser idêntico ao do banco).
[Table("Motorista")]
public class MotoristaRow : BaseModel
{
    [PrimaryKey("id", false)]
    public long Id { get; set; }

    [Column("nome")]
    public string Nome { get; set; } = string.Empty;

    [Column("status")]
    public string? Status { get; set; }

    [Column("usuario_id")]
    public Guid? UsuarioId { get; set; }

    public Motorista ToDomain() => new()
    {
        Id = Id,
        Nome = Nome,
        UsuarioId = UsuarioId,
        Ativo = !string.Equals(Status, "inativo", StringComparison.OrdinalIgnoreCase)
    };
}
