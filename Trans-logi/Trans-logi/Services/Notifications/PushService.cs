#if ANDROID
using Plugin.FirebasePushNotifications;
using Trans_logi.Services.Auth;

namespace Trans_logi.Services.Notifications;

// Fase 2: notificações reais pelo Firebase Cloud Messaging (somente Android por enquanto).
// Em outras plataformas continua valendo o NullPushService (veja MauiProgram).
public sealed class PushService : IPushService
{
    private readonly IFirebasePushNotification _firebase;
    private readonly INotificationPermissions _permissoes;
    private readonly Supabase.Client _supabase;
    private bool _eventosLigados;

    public event Action? NotificacaoRecebida;

    public PushService(
        IFirebasePushNotification firebase,
        INotificationPermissions permissoes,
        Supabase.Client supabase)
    {
        _firebase = firebase;
        _permissoes = permissoes;
        _supabase = supabase;
    }

    public async Task RegistrarDispositivoAsync()
    {
        LigarEventos();

        // Android 13+: mostra o pedido de permissão para notificações (só aparece na primeira vez).
        await _permissoes.RequestPermissionAsync();

        // Obtém o token do aparelho no Firebase...
        await _firebase.RegisterForPushNotificationsAsync();

        // ...e grava no Supabase, vinculado ao usuário logado.
        await SalvarTokenAsync();
    }

    public async Task RemoverDispositivoAsync()
    {
        var token = _firebase.Token;
        if (string.IsNullOrWhiteSpace(token) || _supabase.Auth.CurrentSession is null)
            return;

        await _supabase.Rpc("remover_dispositivo", new Dictionary<string, object?>
        {
            ["p_token"] = token
        });
    }

    private async Task SalvarTokenAsync()
    {
        var token = _firebase.Token;
        if (string.IsNullOrWhiteSpace(token) || _supabase.Auth.CurrentSession is null)
            return;

        await _supabase.Rpc("registrar_dispositivo", new Dictionary<string, object?>
        {
            ["p_token"] = token,
            ["p_plataforma"] = "android"
        });
    }

    private void LigarEventos()
    {
        if (_eventosLigados)
            return;

        _eventosLigados = true;

        // O Firebase pode trocar o token do aparelho; quando isso acontece, atualiza no Supabase.
        _firebase.TokenRefreshed += async (_, _) =>
        {
            try { await SalvarTokenAsync(); } catch (Exception) { }
        };

        // Chegou uma notificação com o app aberto.
        _firebase.NotificationReceived += (_, _) => NotificacaoRecebida?.Invoke();

        // O usuário tocou na notificação: avisa as telas e, se for administrador, abre a tela de Equipe.
        _firebase.NotificationOpened += (_, _) =>
            MainThread.BeginInvokeOnMainThread(async () =>
            {
                NotificacaoRecebida?.Invoke();

                if (Sessao.PerfilAtual == Perfil.Administrador)
                    await Shell.Current.GoToAsync("//EquipePage");
            });
    }
}
#endif
