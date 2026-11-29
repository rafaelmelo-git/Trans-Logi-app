using Trans_logi.Helpers;
using Trans_logi.Services.Auth;
using IconPath = Microsoft.Maui.Controls.Shapes.Path;
using DotShape = Microsoft.Maui.Controls.Shapes.Ellipse;

namespace Trans_logi.Controls;

public partial class BottomNavBar : ContentView
{
    // Pontinho da aba ativa: troca a cor de preenchimento em vez de mexer na transparência da view,
    // porque no Android o Opacity do retângulo colorido aparece como quadrado escuro.
    private static readonly Brush PontoAtivo = new SolidColorBrush(Color.FromArgb("#F2B705"));

    // Uso: <ctrl:BottomNavBar Grid.Row="2" Active="Home" />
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
        AplicarPerfil();
        Refresh();
        Loaded += async (_, _) =>
        {
            AplicarPerfil();
            await AnimarAtivoAsync();
        };
    }

    // Mostra só as abas que o perfil logado pode acessar (RBAC do protótipo).
    private void AplicarPerfil()
    {
        string[] chaves = { "Home", "Financeiro", "Frota", "Viagens", "Equipe" };
        View[] abas = { HomeTab, FinanceiroTab, FrotaTab, ViagensTab, EquipeTab };

        for (int i = 0; i < chaves.Length; i++)
        {
            bool visivel = Sessao.PodeAcessar(chaves[i]);
            abas[i].IsVisible = visivel;
            TabsGrid.ColumnDefinitions[i].Width = visivel ? GridLength.Star : new GridLength(0);
        }
    }

    private void Refresh()
    {
        Apply("Home", HomeIcon, HomeLabel, HomeDot);
        Apply("Financeiro", FinanceiroIcon, FinanceiroLabel, FinanceiroDot);
        Apply("Frota", FrotaIcon, FrotaLabel, FrotaDot);
        Apply("Viagens", ViagensIcon, ViagensLabel, ViagensDot);
        Apply("Equipe", EquipeIcon, EquipeLabel, EquipeDot);
    }

    private void Apply(string key, IconPath icon, Label label, DotShape dot)
    {
        bool ativo = string.Equals(Active, key, StringComparison.OrdinalIgnoreCase);
        var cor = Color.FromArgb(ativo ? "#1E2124" : "#5B6470");

        icon.Stroke = new SolidColorBrush(cor);
        label.TextColor = cor;
        dot.Fill = ativo ? PontoAtivo : Brush.Transparent;
    }

    private async void OnTabTapped(object? sender, TappedEventArgs e)
    {
        var key = e.Parameter as string;
        if (string.IsNullOrEmpty(key) || string.Equals(key, Active, StringComparison.OrdinalIgnoreCase))
            return;

        // Rotas do AppShell: HomePage, FinanceiroPage, FrotaPage, ViagensPage, EquipePage
        await Shell.Current.GoToAsync($"//{key}Page");
    }

    // Pequena "pulsada" no ícone da aba ativa e o pontinho amarelo entrando com mola.
    private async Task AnimarAtivoAsync()
    {
        IconPath? icone = null;
        DotShape? ponto = null;

        switch (Active?.ToLowerInvariant())
        {
            case "home": icone = HomeIcon; ponto = HomeDot; break;
            case "financeiro": icone = FinanceiroIcon; ponto = FinanceiroDot; break;
            case "frota": icone = FrotaIcon; ponto = FrotaDot; break;
            case "viagens": icone = ViagensIcon; ponto = ViagensDot; break;
            case "equipe": icone = EquipeIcon; ponto = EquipeDot; break;
        }

        if (icone is null || ponto is null)
            return;

        ponto.Fill = PontoAtivo;
        ponto.Scale = 0;

        await Task.WhenAll(
            Motion.ScaleAsync(ponto, 1, 260, Easing.SpringOut),
            PulsarAsync(icone));
    }

    private static async Task PulsarAsync(IconPath icone)
    {
        await Motion.ScaleAsync(icone, 1.0, 120, Easing.CubicOut);
        await Motion.ScaleAsync(icone, 0.8, 200, Easing.SpringOut);   // 0.8 é a escala base do ícone
    }
}
