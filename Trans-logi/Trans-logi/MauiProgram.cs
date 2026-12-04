using Microsoft.Extensions.Logging;
using Supabase;
using Trans_logi.Services.Auth;
using Trans_logi.Controllers;
using Trans_logi.Services.Financeiro;
using Trans_logi.Services.Frota;
using Trans_logi.Services.Viagens;
using Trans_logi.ViewModels.Auth;
using Trans_logi.Views.Auth;
using Trans_logi.Views.Home;
using Trans_logi.Views.Financeiro;
using Trans_logi.Views.Frota;
using Trans_logi.Views.Viagens;
using Trans_logi.Views.Equipe;
using Trans_logi.Services.Equipe;
using Trans_logi.Services.Notifications;

#if ANDROID
using Plugin.FirebasePushNotifications;
#endif

namespace Trans_logi
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                    fonts.AddFont("Oswald-SemiBold.ttf", "OswaldSemiBold");
                    fonts.AddFont("IBMPlexSans-Regular.ttf", "IBMPlexSans");
                    fonts.AddFont("IBMPlexSans-Medium.ttf", "IBMPlexSansMedium");
                });
#if ANDROID
            builder.UseFirebasePushNotifications();
#endif

#if DEBUG
            builder.Logging.AddDebug();
#endif 

            builder.Services.AddSingleton(provider => new Client(
                "https://skhxqlsspisuydvgfchq.supabase.co/",
                "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJpc3MiOiJzdXBhYmFzZSIsInJlZiI6InNraHhxbHNzcGlzdXlkdmdmY2hxIiwicm9sZSI6ImFub24iLCJpYXQiOjE3OTAzOTY1MzEsImV4cCI6MjEwNTk3MjUzMX0.05zQAmWv2N49gnpWAtZpAqLSxheJ2lE8Os399raVxkw",
                new SupabaseOptions { AutoRefreshToken = true, AutoConnectRealtime = false }
            ));

            builder.Services.AddSingleton<IAuthService, SupabaseAuthService>();
            builder.Services.AddSingleton<IFinanceiroService, FinanceiroService>();
            builder.Services.AddSingleton<IFrotaService, FrotaService>();
            builder.Services.AddTransient<FrotaController>();
            builder.Services.AddSingleton<IViagemService, ViagemService>();
            builder.Services.AddTransient<ViagensController>();
            builder.Services.AddTransient<LoginViewModel>();
            builder.Services.AddTransient<LoginPage>();
            builder.Services.AddTransient<PendingApprovalPage>();
            builder.Services.AddTransient<HomePage>();
            builder.Services.AddTransient<FinanceiroPage>();
            builder.Services.AddTransient<FrotaPage>();
            builder.Services.AddTransient<ViagensPage>();
            builder.Services.AddTransient<EquipePage>();
            builder.Services.AddSingleton<IEquipeService, EquipeService>();

#if ANDROID
            builder.Services.AddSingleton<IPushService, PushService>();
#else
builder.Services.AddSingleton<IPushService, NullPushService>();
#endif

            return builder.Build();
        }
    }
}
