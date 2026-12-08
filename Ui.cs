using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Shop;

public static class Ui
{
    public static SolidColorBrush Brush(string hex)
    {
        var b = (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
        b.Freeze();
        return b;
    }

    public static void Setup(Window w)
    {
        w.FontFamily = new FontFamily(Theme.Font);
        w.Background = Brushes.White;
    }

    static BitmapImage? _placeholder;
    public static BitmapImage Placeholder()
    {
        if (_placeholder == null)
        {
            _placeholder = new BitmapImage(new Uri("pack://application:,,,/Assets/picture.png"));
            _placeholder.Freeze();
        }
        return _placeholder;
    }

    public static BitmapImage LoadImage(string? photo)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(photo))
            {
                var path = Path.Combine(Db.ImagesDir, photo);
                if (File.Exists(path))
                {
                    var b = new BitmapImage();
                    b.BeginInit();
                    b.CacheOption = BitmapCacheOption.OnLoad;
                    b.UriSource = new Uri(path);
                    b.EndInit();
                    b.Freeze();
                    return b;
                }
            }
        }
        catch { }
        return Placeholder();
    }

    public static void Error(string msg) => MessageBox.Show(msg, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
}
