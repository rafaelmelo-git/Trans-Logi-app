namespace Trans_logi.Services.Notifications;

public interface IPushService
{
    // Pede permissão, registra o aparelho no Firebase e grava o token no Supabase (para o usuário logado).
    Task RegistrarDispositivoAsync();

    // Apaga o token deste aparelho do usuário atual (chamar ANTES de sair da conta).
    Task RemoverDispositivoAsync();

    // Disparado quando chega ou é aberta uma notificação (usado para atualizar telas).
    event Action? NotificacaoRecebida;
}
