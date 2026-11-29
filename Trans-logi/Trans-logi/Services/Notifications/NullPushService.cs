namespace Trans_logi.Services.Notifications;

// Versão "vazia": não faz nada. Fica registrada enquanto o Firebase não está configurado (fase 1)
// e em plataformas sem push (Windows, iOS por enquanto).
public class NullPushService : IPushService
{
#pragma warning disable CS0067
    public event Action? NotificacaoRecebida;
#pragma warning restore CS0067

    public Task RegistrarDispositivoAsync() => Task.CompletedTask;

    public Task RemoverDispositivoAsync() => Task.CompletedTask;
}
