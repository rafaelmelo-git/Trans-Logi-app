using Android.App;
using Android.Content.PM;

namespace Trans_logi;

// O plugin de notificações exige LaunchMode.SingleTask (o template vem com SingleTop).
// Não há [IntentFilter] aqui: o retorno do login com Google fica na WebAuthenticationCallbackActivity.
[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTask,
    ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode |
                           ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
}
