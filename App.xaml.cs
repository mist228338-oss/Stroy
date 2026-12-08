using System.Windows;

namespace Shop;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        try { Db.Init(); }
        catch (Exception ex)
        {
            MessageBox.Show("Не удалось открыть базу данных:\n" + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
            return;
        }
        Resources["Bg2Brush"] = Ui.Brush(Theme.Bg2);
        Resources["AccentBrush"] = Ui.Brush(Theme.Accent);
        Resources["OnBg2Brush"] = Ui.Brush(Theme.OnBg2);
        Resources["OnAccentBrush"] = Ui.Brush(Theme.OnAccent);
        base.OnStartup(e);
    }
}
