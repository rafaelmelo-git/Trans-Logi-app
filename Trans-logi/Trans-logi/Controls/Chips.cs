namespace Trans_logi.Controls;

public static class Chips
{
    // Pinta um chip como ativo (escuro) ou inativo (branco com borda).
    public static void Aplicar(Border chip, Label label, bool ativo, string corAtiva = "#1E2124")
    {
        chip.BackgroundColor = Color.FromArgb(ativo ? corAtiva : "#FFFFFF");
        chip.Stroke = new SolidColorBrush(Color.FromArgb(ativo ? corAtiva : "#E2E1D9"));
        label.TextColor = ativo ? Colors.White : Color.FromArgb("#5B6470");
        label.FontAttributes = ativo ? FontAttributes.Bold : FontAttributes.None;
    }
}
