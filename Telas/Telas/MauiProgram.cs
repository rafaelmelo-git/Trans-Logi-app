using Microsoft.Extensions.Logging;
using Telas.Dados;
using Telas.Paginas;
using Telas.Servicos;

namespace Telas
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
                });

            builder.Services.AddDbContext<PlaceholderDbContext>();
            builder.Services.AddScoped<IFinanceiroService, FinanceiroService>();
            builder.Services.AddTransient<FinanceiroPage>();

#if DEBUG
    		builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
