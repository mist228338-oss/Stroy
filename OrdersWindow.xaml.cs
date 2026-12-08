using System.Windows;
using System.Windows.Input;

namespace Shop;

public partial class OrdersWindow : Window
{
    public OrdersWindow()
    {
        InitializeComponent();
        Ui.Setup(this);
        AdminBar.Visibility = Session.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
        Reload();
    }

    void Reload() => OrdersGrid.ItemsSource = Db.Orders();

    void Add_Click(object sender, RoutedEventArgs e)
    {
        if (new OrderEditWindow(null) { Owner = this }.ShowDialog() == true) Reload();
    }

    void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (OrdersGrid.SelectedItem is not Order o) { Ui.Error("Выберите заказ в таблице"); return; }
        if (new OrderEditWindow(o) { Owner = this }.ShowDialog() == true) Reload();
    }

    void Grid_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (Session.IsAdmin && OrdersGrid.SelectedItem is Order) Edit_Click(sender, e);
    }

    void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (OrdersGrid.SelectedItem is not Order o) { Ui.Error("Выберите заказ в таблице"); return; }
        if (MessageBox.Show($"Удалить заказ №{o.Id}?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        Db.DeleteOrder(o.Id);
        Reload();
    }
}
