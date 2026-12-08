using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Shop;

public class ProductVM
{
    static readonly CultureInfo Ru = CultureInfo.GetCultureInfo("ru-RU");
    static readonly Brush White = Ui.Brush("#FFFFFF");
    static readonly Brush DiscountBg = Ui.Brush(Theme.DiscountBg);
    static readonly Brush DiscountFg = Ui.Brush(Theme.DiscountText);
    static readonly Brush Black = Ui.Brush("#222222");

    public Product P { get; }
    public ProductVM(Product p)
    {
        P = p;
        bool hot = p.Discount > Theme.DiscountLimit;
        Bg = hot ? DiscountBg : White;
        Fg = hot ? DiscountFg : Black;
    }

    public Brush Bg { get; }
    public Brush Fg { get; }
    public string Name => P.Name;
    public string Description => P.Description;
    public BitmapImage Image => Ui.LoadImage(P.Photo);
    public string Meta =>
        $"Категория: {P.Category}\nПроизводитель: {P.Manufacturer} · Поставщик: {P.Supplier}\n" +
        $"Артикул: {P.Article} · Ед. изм.: {P.Unit} · " + (P.Stock > 0 ? $"На складе: {P.Stock}" : "Нет на складе");
    public string OldPrice => string.Format(Ru, "{0:N2} ₽", P.Price);
    public string NewPrice => string.Format(Ru, "{0:N2} ₽", P.FinalPrice);
    public Visibility OldVis => P.Discount > 0 ? Visibility.Visible : Visibility.Collapsed;
    public string DiscountText => P.Discount > 0 ? $"−{P.Discount}%" : "";
    public Visibility AdminVis => Session.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
}

public partial class MainWindow : Window
{
    bool _ready;

    public MainWindow()
    {
        InitializeComponent();
        Ui.Setup(this);
        UserText.Text = Session.RoleName + (Session.Fio.Length > 0 ? ": " + Session.Fio : "");
        OrdersBtn.Visibility = Session.Advanced ? Visibility.Visible : Visibility.Collapsed;
        Toolbar.Visibility = Session.Advanced ? Visibility.Visible : Visibility.Collapsed;
        AddBtn.Visibility = Session.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
        if (Session.Advanced) { FillSuppliers(); SortCombo.SelectedIndex = 0; }
        _ready = true;
        Reload();
    }

    void FillSuppliers()
    {
        var keep = SupplierCombo.SelectedIndex > 0 ? (string)SupplierCombo.SelectedItem : null;
        var items = new List<string> { "Все поставщики" };
        items.AddRange(Db.Suppliers());
        SupplierCombo.ItemsSource = items;
        SupplierCombo.SelectedIndex = keep != null && items.Contains(keep) ? items.IndexOf(keep) : 0;
    }

    void Reload()
    {
        if (!_ready) return;
        // гость и клиент: без поиска, фильтрации и сортировки
        string q = Session.Advanced ? SearchBox.Text : "";
        string sup = Session.Advanced && SupplierCombo.SelectedIndex > 0 ? (string)SupplierCombo.SelectedItem : "";
        int sort = Session.Advanced ? SortCombo.SelectedIndex : 0;
        var list = Db.Products(q, sup, sort).Select(p => new ProductVM(p)).ToList();
        ProductList.ItemsSource = list;
        EmptyText.Visibility = list.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    void Filter_Changed(object sender, EventArgs e) => Reload();

    void Add_Click(object sender, RoutedEventArgs e)
    {
        var w = new ProductEditWindow(null) { Owner = this };
        if (w.ShowDialog() == true) { FillSuppliers(); Reload(); }
    }

    void Edit_Click(object sender, RoutedEventArgs e)
    {
        var vm = (ProductVM)((FrameworkElement)sender).DataContext;
        var w = new ProductEditWindow(vm.P) { Owner = this };
        if (w.ShowDialog() == true) { FillSuppliers(); Reload(); }
    }

    void Delete_Click(object sender, RoutedEventArgs e)
    {
        var vm = (ProductVM)((FrameworkElement)sender).DataContext;
        if (MessageBox.Show($"Удалить товар «{vm.Name}»?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        try { Db.DeleteProduct(vm.P); FillSuppliers(); Reload(); }
        catch (InvalidOperationException ex) { Ui.Error(ex.Message); }
    }

    void Orders_Click(object sender, RoutedEventArgs e) => new OrdersWindow { Owner = this }.ShowDialog();

    void Logout_Click(object sender, RoutedEventArgs e)
    {
        var w = new LoginWindow();
        Application.Current.MainWindow = w;
        w.Show();
        Close();
    }
}
