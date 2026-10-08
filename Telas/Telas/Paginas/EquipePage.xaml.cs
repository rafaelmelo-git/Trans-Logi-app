namespace Telas.Paginas;

public partial class EquipePage : ContentPage
{
    public EquipePage()
    {
        InitializeComponent();

        PerfilPendente.ItemsSource = new List<string>
        {
            "Administrador", "Gestor de Frota", "Financeiro", "Operador"
        };
    }

    // Ao escolher um perfil, o usuário deixa de estar "Aguardando aprovação".
    private void OnPerfilSelecionado(object? sender, EventArgs e)
    {
        if (PerfilPendente.SelectedIndex < 0 || PerfilPendente.SelectedItem is not string perfil)
            return;

        SubLightning.Text = perfil;
        TagLightning.BackgroundColor = Color.FromArgb("#E7F1EC");
        TagLightningLabel.TextColor = Color.FromArgb("#2E7D5B");
        TagLightningLabel.Text = "Ativo";
        PerfilPendente.IsVisible = false;

        Toast.Mostrar($"Perfil \"{perfil}\" definido para Lightning McQueen.");
    }
}
