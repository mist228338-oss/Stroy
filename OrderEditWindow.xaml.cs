using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;

namespace Shop;

public partial class OrderEditWindow : Window
{
    static readonly string[] Statuses = { "Новый", "В обработке", "Завершен", "Отменен" };
    readonly Order? _o;
    readonly ObservableCollection<OrderItem> _items = new();

    public OrderEditWindow(Order? o)
    {
        InitializeComponent();
        Ui.Setup(this);
        _o = o;
        Heading.Text = o == null ? "Новый заказ" : $"Редактирование заказа №{o.Id}";
        Title = Heading.Text;

        PickupBox.ItemsSource = Db.Pickups();
        ClientBox.ItemsSource = Db.Clients();
        ProductBox.ItemsSource = Db.Products("", "", 0);
        ProductBox.SelectedIndex = 0;
        var st = Statuses.ToList();
        if (o != null && !st.Contains(o.Status)) st.Add(o.Status);
        StatusBox.ItemsSource = st;
        ItemsList.ItemsSource = _items;

        if (o == null) { StatusBox.SelectedIndex = 0; OrderDate.SelectedDate = DateTime.Today; return; }

        foreach (var i in o.Items)
            _items.Add(new OrderItem { Article = i.Article, Name = i.Name, Qty = i.Qty, Price = i.Price, Discount = i.Discount });
        PickupBox.SelectedValue = o.PickupId;
        ClientBox.Text = o.Client;
        CodeBox.Text = o.Code;
        StatusBox.SelectedItem = o.Status;
        if (Order.TryParseDate(o.DateOrder, out var d1)) OrderDate.SelectedDate = d1;
        if (Order.TryParseDate(o.DateDelivery, out var d2)) DeliveryDate.SelectedDate = d2;
        var bad = new List<string>();
        if (OrderDate.SelectedDate == null) bad.Add($"дата заказа («{o.DateOrder}»)");
        if (DeliveryDate.SelectedDate == null) bad.Add($"дата доставки («{o.DateDelivery}»)");
        if (bad.Count > 0)
        {
            DateWarn.Text = "Исходные данные некорректны: " + string.Join(", ", bad) + ". Укажите правильную дату.";
            DateWarn.Visibility = Visibility.Visible;
        }
    }

    void AddItem_Click(object sender, RoutedEventArgs e)
    {
        if (ProductBox.SelectedItem is not Product p) { Ui.Error("Выберите товар"); return; }
        if (!int.TryParse(QtyBox.Text.Trim(), out var qty) || qty < 1) { Ui.Error("Количество — целое число от 1"); return; }
        var existing = _items.FirstOrDefault(i => i.Article == p.Article);
        if (existing != null) _items.Remove(existing);
        _items.Add(new OrderItem { Article = p.Article, Name = p.Name, Qty = qty + (existing?.Qty ?? 0), Price = p.Price, Discount = p.Discount });
    }

    void RemoveItem_Click(object sender, RoutedEventArgs e)
    {
        if (ItemsList.SelectedItem is OrderItem i) _items.Remove(i);
    }

    void Save_Click(object sender, RoutedEventArgs e)
    {
        var err = new List<string>();
        if (OrderDate.SelectedDate == null) err.Add("Укажите дату заказа");
        if (DeliveryDate.SelectedDate == null) err.Add("Укажите дату доставки");
        if (OrderDate.SelectedDate != null && DeliveryDate.SelectedDate != null && DeliveryDate.SelectedDate < OrderDate.SelectedDate)
            err.Add("Дата доставки не может быть раньше даты заказа");
        if (PickupBox.SelectedValue == null) err.Add("Выберите пункт выдачи");
        if (string.IsNullOrWhiteSpace(ClientBox.Text)) err.Add("Укажите клиента");
        if (StatusBox.SelectedItem == null) err.Add("Выберите статус");
        if (_items.Count == 0) err.Add("В заказе должен быть хотя бы один товар");
        if (err.Count > 0) { Ui.Error(string.Join("\n", err)); return; }

        var o = new Order
        {
            Id = _o?.Id ?? 0,
            DateOrder = OrderDate.SelectedDate!.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            DateDelivery = DeliveryDate.SelectedDate!.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            PickupId = (int)PickupBox.SelectedValue,
            Client = ClientBox.Text.Trim(),
            Code = CodeBox.Text.Trim(),
            Status = (string)StatusBox.SelectedItem,
            Items = _items.ToList()
        };
        try { Db.SaveOrder(o, _o == null); DialogResult = true; }
        catch (Exception ex) { Ui.Error("Не удалось сохранить: " + ex.Message); }
    }
}
