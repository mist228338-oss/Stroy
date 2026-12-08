using System.Globalization;

namespace Shop;

public record Product(string Article, string Name, string Unit, decimal Price, string Supplier, string Manufacturer,
                      string Category, int Discount, int Stock, string Description, string? Photo)
{
    public decimal FinalPrice => Math.Round(Price * (100 - Discount) / 100m, 2);
}

public record Pickup(int Id, string Address);

public class OrderItem
{
    public string Article { get; set; } = "";
    public string Name { get; set; } = "";
    public int Qty { get; set; }
    public decimal Price { get; set; }
    public int Discount { get; set; }
    public string Display => $"{Article} — {Name} × {Qty}";
}

public class Order
{
    public int Id { get; set; }
    public string DateOrder { get; set; } = "";
    public string DateDelivery { get; set; } = "";
    public int PickupId { get; set; }
    public string Address { get; set; } = "";
    public string Client { get; set; } = "";
    public string Code { get; set; } = "";
    public string Status { get; set; } = "";
    public List<OrderItem> Items { get; set; } = new();

    public string ItemsText => string.Join("\n", Items.Select(i => $"{i.Article} × {i.Qty}"));
    public decimal Total => Items.Sum(i => Math.Round(i.Price * (100 - i.Discount) / 100m, 2) * i.Qty);
    public string DateOrderText => Fmt(DateOrder);
    public string DateDeliveryText => Fmt(DateDelivery);

    public static bool TryParseDate(string s, out DateTime d) =>
        DateTime.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d);
    static string Fmt(string s) => TryParseDate(s, out var d) ? d.ToString("dd.MM.yyyy") : s;
}

public static class Session
{
    public static string Role = "guest";   // guest | client | manager | admin
    public static string Fio = "";
    public static bool IsAdmin => Role == "admin";
    public static bool Advanced => Role == "admin" || Role == "manager";
    public static string RoleName => Role switch { "admin" => "Администратор", "manager" => "Менеджер", "client" => "Клиент", _ => "Гость" };
    public static void Reset() { Role = "guest"; Fio = ""; }
}
