namespace Trans_logi.Models;

// Item do seletor "Vincular à viagem" do Financeiro.
public class ViagemOpcao
{
    public ViagemOpcao(long id, string texto)
    {
        Id = id;
        Texto = texto;
    }

    public long Id { get; }
    public string Texto { get; }

    public override string ToString() => Texto;
}
