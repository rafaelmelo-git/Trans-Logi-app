using IconPath = Microsoft.Maui.Controls.Shapes.Path;

namespace Telas.Controles;

public partial class BottomNavBar : ContentView
{
    // Uso nas páginas: <ctrl:BottomNavBar Grid.Row="1" Active="Home" />
    // Valores de Active: Home, Financeiro, Frota, Viagens, Equipe
    public static readonly BindableProperty ActiveProperty =
        BindableProperty.Create(
            nameof(Active),
            typeof(string),
            typeof(BottomNavBar),
            string.Empty,
            propertyChanged: (bindable, _, _) => ((BottomNavBar)bindable).Refresh());

    public string Active
    {
        get => (string)GetValue(ActiveProperty);
        set => SetValue(ActiveProperty, value);
    }

    public BottomNavBar()
    {
        InitializeComponent();
        Refresh();
    }

    private void Refresh()
    {
        Apply("Home", HomeIcon, HomeLabel, HomeDot);
        Apply("Financeiro", FinanceiroIcon, FinanceiroLabel, FinanceiroDot);
        Apply("Frota", FrotaIcon, FrotaLabel, FrotaDot);
        Apply("Viagens", ViagensIcon, ViagensLabel, ViagensDot);
        Apply("Equipe", EquipeIcon, EquipeLabel, EquipeDot);
    }

    private void Apply(string key, IconPath icon, Label label, BoxView dot)
    {
        bool ativo = string.Equals(Active, key, StringComparison.OrdinalIgnoreCase);
        var cor = Color.FromArgb(ativo ? "#1E2124" : "#5B6470");

        icon.Stroke = new SolidColorBrush(cor);
        label.TextColor = cor;
        dot.Opacity = ativo ? 1 : 0;
    }

    private async void OnTabTapped(object? sender, TappedEventArgs e)
    {
        var key = e.Parameter as string;
        if (string.IsNullOrEmpty(key) || string.Equals(key, Active, StringComparison.OrdinalIgnoreCase))
            return;

        // Rotas do AppShell: HomePage, FinanceiroPage, FrotaPage, ViagensPage, EquipePage
        await Shell.Current.GoToAsync($"//{key}Page");
    }
}
