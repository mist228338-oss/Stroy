using System.Globalization;
using System.IO;
using System.Windows;
using Microsoft.Win32;

namespace Shop;

public partial class ProductEditWindow : Window
{
    readonly Product? _p;
    string? _photo;        // имя файла в папке Images
    string? _newPhotoSrc;  // выбранный пользователем файл (копируется при сохранении)

    public ProductEditWindow(Product? p)
    {
        InitializeComponent();
        Ui.Setup(this);
        _p = p;
        Heading.Text = p == null ? "Новый товар" : "Редактирование товара";
        Title = Heading.Text;
        if (p != null)
        {
            ArticleBox.Text = p.Article; ArticleBox.IsReadOnly = true;
            NameBox.Text = p.Name; UnitBox.Text = p.Unit; CategoryBox.Text = p.Category;
            ManufacturerBox.Text = p.Manufacturer; SupplierBox.Text = p.Supplier;
            PriceBox.Text = p.Price.ToString(CultureInfo.CurrentCulture);
            DiscountBox.Text = p.Discount.ToString(); StockBox.Text = p.Stock.ToString();
            DescBox.Text = p.Description; _photo = p.Photo;
        }
        Preview.Source = Ui.LoadImage(_photo);
    }

    void Photo_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = "Изображения|*.png;*.jpg;*.jpeg;*.gif;*.bmp" };
        if (dlg.ShowDialog() != true) return;
        if (new FileInfo(dlg.FileName).Length > 5 * 1024 * 1024) { Ui.Error("Изображение больше 5 МБ"); return; }
        _newPhotoSrc = dlg.FileName;
        try
        {
            var b = new System.Windows.Media.Imaging.BitmapImage();
            b.BeginInit(); b.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad; b.UriSource = new Uri(dlg.FileName); b.EndInit();
            Preview.Source = b;
        }
        catch { Ui.Error("Не удалось открыть изображение"); _newPhotoSrc = null; }
    }

    static bool TryDec(string s, out decimal d) =>
        decimal.TryParse(s.Trim(), NumberStyles.Number, CultureInfo.CurrentCulture, out d) ||
        decimal.TryParse(s.Trim().Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out d);

    void Save_Click(object sender, RoutedEventArgs e)
    {
        var err = new List<string>();
        string article = ArticleBox.Text.Trim(), name = NameBox.Text.Trim(), unit = UnitBox.Text.Trim(),
               cat = CategoryBox.Text.Trim(), man = ManufacturerBox.Text.Trim(), sup = SupplierBox.Text.Trim();
        if (article.Length == 0) err.Add("Укажите артикул");
        if (name.Length == 0) err.Add("Укажите наименование");
        if (unit.Length == 0) err.Add("Укажите единицу измерения");
        if (cat.Length == 0) err.Add("Укажите категорию");
        if (man.Length == 0) err.Add("Укажите производителя");
        if (sup.Length == 0) err.Add("Укажите поставщика");
        if (!TryDec(PriceBox.Text, out var price) || price < 0) err.Add("Цена должна быть числом не меньше 0");
        if (!int.TryParse(DiscountBox.Text.Trim(), out var disc) || disc < 0 || disc > 100) err.Add("Скидка — целое число от 0 до 100");
        if (!int.TryParse(StockBox.Text.Trim(), out var stock) || stock < 0) err.Add("Количество на складе — целое число не меньше 0");
        if (err.Count > 0) { Ui.Error(string.Join("\n", err)); return; }

        try
        {
            string? photo = _photo;
            if (_newPhotoSrc != null)
            {
                photo = "u_" + Guid.NewGuid().ToString("N")[..10] + Path.GetExtension(_newPhotoSrc).ToLowerInvariant();
                File.Copy(_newPhotoSrc, Path.Combine(Db.ImagesDir, photo));
                if (_photo != null && _photo.StartsWith("u_")) { try { File.Delete(Path.Combine(Db.ImagesDir, _photo)); } catch { } }
            }
            Db.SaveProduct(new Product(article, name, unit, price, sup, man, cat, disc, stock, DescBox.Text.Trim(), photo), _p == null);
            DialogResult = true;
        }
        catch (InvalidOperationException ex) { Ui.Error(ex.Message); }
        catch (Exception ex) { Ui.Error("Не удалось сохранить: " + ex.Message); }
    }
}
