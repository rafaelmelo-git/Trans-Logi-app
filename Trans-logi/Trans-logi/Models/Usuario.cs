using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace Trans_logi.Models;

[Table("usuarios")]
public class Usuario : BaseModel
{
    [PrimaryKey("id")]
    public Guid Id { get; set; }

    [Column("nome")]
    public string Nome { get; set; } = string.Empty;

    [Column("email")]
    public string Email { get; set; } = string.Empty;

    [Column("perfil")]
    public string? Perfil { get; set; }

    [Column("status")]
    public string? Status { get; set; } = "aguardando_aprovacao";
}