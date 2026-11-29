using Trans_logi.Controls;
using Trans_logi.Helpers;
using Trans_logi.Models;
using Trans_logi.Services.Auth;
using Trans_logi.Services.Equipe;
using RoundRectangle = Microsoft.Maui.Controls.Shapes.RoundRectangle;

namespace Trans_logi.Views.Equipe;

public partial class EquipePage : ContentPage
{
    private readonly IEquipeService _equipe;
    private readonly Dictionary<string, Border> _opcoes = new();

    private List<Usuario> _usuarios = new();
    private string _filtro = "pendentes";
    private Usuario? _selecionado;
    private string? _perfilEscolhido;
    private bool _salvando;

    public EquipePage() : this(
        IPlatformApplication.Current!.Services.GetRequiredService<IEquipeService>())
    {
    }

    public EquipePage(IEquipeService equipe)
    {
        InitializeComponent();
        _equipe = equipe;

        CriarOpcoesDePerfil();
        Motion.AttachPressFeedback(this);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!await Sessao.GarantirAcessoAsync("Equipe"))
            return;

        _ = Motion.EnterPageAsync(this);
        await CarregarAsync();
    }

    // ---------------------------------------------------------------- lista

    private async Task CarregarAsync()
    {
        Spinner.IsVisible = Spinner.IsRunning = true;
        try
        {
            _usuarios = await _equipe.ListarAsync();
            AtualizarResumo();
            Renderizar();
        }
        catch (Exception ex)
        {
            Toast.Mostrar(MensagemAmigavel(ex, "Não foi possível carregar a equipe."));
        }
        finally
        {
            Spinner.IsVisible = Spinner.IsRunning = false;
        }
    }

    private void AtualizarResumo()
    {
        int pendentes = _usuarios.Count(u => u.Status == "aguardando_aprovacao");

        if (pendentes == 0)
        {
            ResumoBorder.BackgroundColor = Color.FromArgb("#EAEAE4");
            ResumoLabel.Text = "Nenhum usuário aguardando aprovação.";
        }
        else
        {
            ResumoBorder.BackgroundColor = Color.FromArgb("#FBF2DA");
            ResumoLabel.Text = pendentes == 1
                ? "1 usuário aguardando aprovação. Toque nele para escolher o perfil."
                : $"{pendentes} usuários aguardando aprovação. Toque em um deles para escolher o perfil.";
        }
    }

    private void Renderizar()
    {
        var lista = _filtro switch
        {
            "pendentes" => _usuarios.Where(u => u.Status == "aguardando_aprovacao"),
            "ativos" => _usuarios.Where(u => u.Status == "ativo"),
            _ => _usuarios.AsEnumerable()
        };

        ListaUsuarios.Children.Clear();
        foreach (var usuario in lista)
        {
            var linha = CriarLinha(usuario);
            Motion.AttachPressFeedback(linha);
            ListaUsuarios.Children.Add(linha);
        }

        VazioLabel.IsVisible = ListaUsuarios.Children.Count == 0;
        _ = Motion.StaggerAsync(ListaUsuarios.Children.OfType<View>());
    }

    private View CriarLinha(Usuario u)
    {
        var (fundoTag, corTag, textoTag) = u.Status switch
        {
            "aguardando_aprovacao" => ("#F7E9E7", "#B23A2E", "Aguardando aprovação"),
            "ativo" => ("#E7F1EC", "#2E7D5B", "Ativo"),
            _ => ("#EAEAE4", "#5B6470", "Inativo")
        };

        var inicial = string.IsNullOrWhiteSpace(u.Nome) ? "?" : u.Nome.Trim()[0].ToString().ToUpperInvariant();

        var avatar = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(9) },
            StrokeThickness = 0,
            BackgroundColor = Color.FromArgb("#EAEAE4"),
            WidthRequest = 36,
            HeightRequest = 36,
            VerticalOptions = LayoutOptions.Start,
            Content = new Label
            {
                Text = inicial,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb("#1E2124"),
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            }
        };

        var tag = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(10) },
            StrokeThickness = 0,
            BackgroundColor = Color.FromArgb(fundoTag),
            Padding = new Thickness(8, 2),
            HorizontalOptions = LayoutOptions.Start,
            Margin = new Thickness(0, 4, 0, 0),
            Content = new Label { Text = textoTag, FontSize = 10, TextColor = Color.FromArgb(corTag) }
        };

        var subtitulo = u.Status == "aguardando_aprovacao"
            ? u.Email
            : $"{Perfis.Nome(u.Perfil)} · {u.Email}";

        var textos = new VerticalStackLayout
        {
            Spacing = 0,
            Children =
            {
                new Label { Text = string.IsNullOrWhiteSpace(u.Nome) ? u.Email : u.Nome, FontSize = 13.5, TextColor = Color.FromArgb("#1E2124") },
                new Label { Text = subtitulo, FontSize = 11.5, TextColor = Color.FromArgb("#5B6470"), Margin = new Thickness(0, 2, 0, 0) },
                tag
            }
        };

        var grid = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
            ColumnSpacing = 12,
            Padding = new Thickness(0, 11)
        };
        grid.Add(avatar, 0, 0);
        grid.Add(textos, 1, 0);
        grid.Add(new Label { Text = "›", FontSize = 20, TextColor = Color.FromArgb("#9AA0A8"), VerticalOptions = LayoutOptions.Center }, 2, 0);

        var linha = new VerticalStackLayout
        {
            Children = { grid, new BoxView { HeightRequest = 1, Color = Color.FromArgb("#E2E1D9") } }
        };
        linha.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => AbrirPainel(u)) });
        return linha;
    }

    private void OnChipTapped(object? sender, TappedEventArgs e)
    {
        _filtro = e.Parameter as string ?? "pendentes";

        Chips.Aplicar(ChipPend, ChipPendLabel, _filtro == "pendentes");
        Chips.Aplicar(ChipAtivos, ChipAtivosLabel, _filtro == "ativos");
        Chips.Aplicar(ChipTodos, ChipTodosLabel, _filtro == "todos");

        Renderizar();
    }

    // ---------------------------------------------------------------- painel de perfil

    private void CriarOpcoesDePerfil()
    {
        foreach (var perfil in Perfis.Todos)
        {
            var card = new Border
            {
                StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(10) },
                StrokeThickness = 1,
                Stroke = new SolidColorBrush(Color.FromArgb("#E2E1D9")),
                BackgroundColor = Colors.White,
                Padding = new Thickness(12, 10),
                Content = new VerticalStackLayout
                {
                    Spacing = 2,
                    Children =
                    {
                        new Label { Text = perfil.Nome, FontSize = 13, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#1E2124") },
                        new Label { Text = perfil.Telas, FontSize = 11.5, LineHeight = 1.35, TextColor = Color.FromArgb("#5B6470") }
                    }
                }
            };

            var codigo = perfil.Codigo;
            card.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => EscolherPerfil(codigo)) });
            Motion.AttachPressFeedback(card);

            _opcoes[codigo] = card;
            OpcoesPerfil.Children.Add(card);
        }
    }

    private void EscolherPerfil(string codigo)
    {
        if (_selecionado is not null && _selecionado.Id == _equipe.MeuId)
            return;   // o próprio admin não muda o próprio perfil

        _perfilEscolhido = codigo;
        AcessoErro.IsVisible = false;
        PintarOpcoes();
    }

    private void PintarOpcoes()
    {
        foreach (var (codigo, card) in _opcoes)
        {
            bool marcado = codigo == _perfilEscolhido;
            card.Stroke = new SolidColorBrush(Color.FromArgb(marcado ? "#1E2124" : "#E2E1D9"));
            card.StrokeThickness = marcado ? 2 : 1;
            card.BackgroundColor = Color.FromArgb(marcado ? "#F6F6F1" : "#FFFFFF");
        }
    }

    private void AbrirPainel(Usuario u)
    {
        _selecionado = u;
        _perfilEscolhido = u.Perfil;
        bool eVoce = u.Id == _equipe.MeuId;

        PainelTitulo.Text = u.Status switch
        {
            "aguardando_aprovacao" => "Aprovar acesso",
            "inativo" => "Reativar acesso",
            _ => "Alterar perfil de acesso"
        };

        UsuarioNome.Text = string.IsNullOrWhiteSpace(u.Nome) ? u.Email : u.Nome;
        UsuarioEmail.Text = u.Email;

        BtnConfirmar.Text = u.Status switch
        {
            "aguardando_aprovacao" => "Aprovar acesso",
            "inativo" => "Reativar acesso",
            _ => "Salvar perfil"
        };

        BtnConfirmar.IsVisible = !eVoce;
        BtnDesativar.IsVisible = u.Status == "ativo" && !eVoce;
        AutoAviso.IsVisible = eVoce;
        AcessoErro.IsVisible = false;

        PintarOpcoes();
        Painel.Abrir(Overlay, PainelAcesso, Height);
    }

    private void OnFecharPainel(object? sender, EventArgs e) => Painel.Fechar(Overlay);

    private void OnFundoTapped(object? sender, TappedEventArgs e) => Painel.Fechar(Overlay);

    private async void OnConfirmarAcesso(object? sender, EventArgs e)
    {
        if (_selecionado is null || _salvando)
            return;

        if (string.IsNullOrEmpty(_perfilEscolhido))
        {
            AcessoErro.Text = "Escolha um perfil para continuar.";
            AcessoErro.IsVisible = true;
            return;
        }

        bool eraPendente = _selecionado.Status == "aguardando_aprovacao";
        await SalvarAsync(
            _perfilEscolhido,
            "ativo",
            eraPendente
                ? $"{_selecionado.Nome} agora tem acesso como {Perfis.Nome(_perfilEscolhido)}."
                : $"Perfil de {_selecionado.Nome} alterado para {Perfis.Nome(_perfilEscolhido)}.");
    }

    private async void OnDesativar(object? sender, EventArgs e)
    {
        if (_selecionado is null || _salvando)
            return;

        bool confirmou = await DisplayAlert(
            "Desativar acesso",
            $"{_selecionado.Nome} não conseguirá mais usar o app. Deseja continuar?",
            "Desativar", "Cancelar");

        if (!confirmou)
            return;

        await SalvarAsync(_selecionado.Perfil, "inativo", $"Acesso de {_selecionado.Nome} desativado.");
    }

    private async Task SalvarAsync(string? perfil, string status, string mensagemSucesso)
    {
        _salvando = true;
        BtnConfirmar.IsEnabled = BtnDesativar.IsEnabled = false;
        try
        {
            await _equipe.DefinirAcessoAsync(_selecionado!.Id, perfil, status);
            Painel.Fechar(Overlay);
            Toast.Mostrar(mensagemSucesso);
            await CarregarAsync();
        }
        catch (Exception ex)
        {
            AcessoErro.Text = MensagemAmigavel(ex, "Não foi possível salvar. Tente novamente.");
            AcessoErro.IsVisible = true;
        }
        finally
        {
            _salvando = false;
            BtnConfirmar.IsEnabled = BtnDesativar.IsEnabled = true;
        }
    }

    // As regras do banco devolvem frases em português (ex.: "Você não pode remover o seu próprio acesso...").
    private static string MensagemAmigavel(Exception ex, string padrao)
    {
        var texto = ex.Message;

        foreach (var trecho in new[]
        {
            "Apenas administradores",
            "Você não pode remover",
            "Escolha um perfil",
            "Usuário não encontrado"
        })
        {
            int i = texto.IndexOf(trecho, StringComparison.Ordinal);
            if (i >= 0)
            {
                var fim = texto.IndexOfAny(new[] { '"', '\\' }, i);
                return fim > i ? texto[i..fim] : texto[i..];
            }
        }

        return padrao;
    }
}
