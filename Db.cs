using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Data.Sqlite;

namespace Shop;

public static class Db
{
    public static readonly string Dir = AppContext.BaseDirectory;
    public static readonly string ImagesDir = Path.Combine(Dir, "Images");
    static readonly string ConnStr = "Data Source=" + Path.Combine(Dir, "shop.db");

    static SqliteConnection Open()
    {
        var c = new SqliteConnection(ConnStr);
        c.Open();
        Cmd(c, "PRAGMA foreign_keys=ON").ExecuteNonQuery();
        return c;
    }

    static SqliteCommand Cmd(SqliteConnection c, string sql, params object?[] p)
    {
        var cmd = c.CreateCommand();
        cmd.CommandText = sql;
        for (int i = 0; i < p.Length; i++) cmd.Parameters.AddWithValue("$" + i, p[i] ?? DBNull.Value);
        return cmd;
    }

    // ---------- создание БД и первоначальное заполнение из seed.json ----------
    public static void Init()
    {
        Directory.CreateDirectory(ImagesDir);
        using var c = Open();
        Cmd(c, @"
CREATE TABLE IF NOT EXISTS users(id INTEGER PRIMARY KEY, role TEXT NOT NULL, fio TEXT NOT NULL, login TEXT UNIQUE NOT NULL, password TEXT NOT NULL);
CREATE TABLE IF NOT EXISTS pickup(id INTEGER PRIMARY KEY, address TEXT NOT NULL);
CREATE TABLE IF NOT EXISTS products(article TEXT PRIMARY KEY, name TEXT NOT NULL, unit TEXT NOT NULL, price REAL NOT NULL CHECK(price>=0),
  supplier TEXT NOT NULL, manufacturer TEXT NOT NULL, category TEXT NOT NULL, discount INTEGER NOT NULL DEFAULT 0 CHECK(discount BETWEEN 0 AND 100),
  stock INTEGER NOT NULL DEFAULT 0 CHECK(stock>=0), description TEXT, photo TEXT);
CREATE TABLE IF NOT EXISTS orders(id INTEGER PRIMARY KEY, date_order TEXT, date_delivery TEXT, pickup_id INTEGER REFERENCES pickup(id), client TEXT NOT NULL, code TEXT, status TEXT NOT NULL);
CREATE TABLE IF NOT EXISTS order_items(order_id INTEGER NOT NULL REFERENCES orders(id) ON DELETE CASCADE, article TEXT NOT NULL REFERENCES products(article), qty INTEGER NOT NULL CHECK(qty>0), PRIMARY KEY(order_id,article));
").ExecuteNonQuery();

        if (Convert.ToInt64(Cmd(c, "SELECT COUNT(*) FROM users").ExecuteScalar()) > 0) return;

        var json = File.ReadAllText(Path.Combine(Dir, "seed.json"));
        var s = JsonSerializer.Deserialize<Seed>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
        Cmd(c, "BEGIN").ExecuteNonQuery();
        try
        {
        foreach (var u in s.Users) Cmd(c, "INSERT INTO users(role,fio,login,password) VALUES($0,$1,$2,$3)", u.Role, u.Fio, u.Login, u.Password).ExecuteNonQuery();
        for (int i = 0; i < s.Pickup.Count; i++) Cmd(c, "INSERT INTO pickup(id,address) VALUES($0,$1)", i + 1, s.Pickup[i]).ExecuteNonQuery();
        foreach (var p in s.Products)
            Cmd(c, "INSERT INTO products VALUES($0,$1,$2,$3,$4,$5,$6,$7,$8,$9,$10)", p.Article, p.Name, p.Unit, p.Price, p.Supplier, p.Manufacturer, p.Category, p.Discount, p.Stock, p.Description, p.Photo).ExecuteNonQuery();
        foreach (var o in s.Orders)
        {
            Cmd(c, "INSERT INTO orders VALUES($0,$1,$2,$3,$4,$5,$6)", o.Id, o.DateOrder, o.DateDelivery, o.PickupId, o.Client, o.Code, o.Status).ExecuteNonQuery();
            foreach (var i in o.Items) Cmd(c, "INSERT INTO order_items VALUES($0,$1,$2)", o.Id, i.Article, i.Qty).ExecuteNonQuery();
        }
        Cmd(c, "COMMIT").ExecuteNonQuery();
        }
        catch { Cmd(c, "ROLLBACK").ExecuteNonQuery(); throw; }
    }

    // ---------- авторизация ----------
    public static bool Login(string login, string password)
    {
        using var c = Open();
        using var r = Cmd(c, "SELECT role,fio FROM users WHERE login=$0 AND password=$1", login.Trim(), password).ExecuteReader();
        if (!r.Read()) return false;
        Session.Role = r.GetString(0) switch { "Администратор" => "admin", "Менеджер" => "manager", _ => "client" };
        Session.Fio = r.GetString(1);
        return true;
    }

    // ---------- товары ----------
    /// sort: 0 — без сортировки, 1 — склад по возрастанию, 2 — по убыванию
    public static List<Product> Products(string query, string supplier, int sort)
    {
        var list = new List<Product>();
        using (var c = Open())
        using (var r = Cmd(c, "SELECT article,name,unit,price,supplier,manufacturer,category,discount,stock,IFNULL(description,''),photo FROM products ORDER BY rowid").ExecuteReader())
            while (r.Read())
                list.Add(new Product(r.GetString(0), r.GetString(1), r.GetString(2), (decimal)r.GetDouble(3), r.GetString(4), r.GetString(5),
                    r.GetString(6), r.GetInt32(7), r.GetInt32(8), r.GetString(9), r.IsDBNull(10) ? null : r.GetString(10)));

        IEnumerable<Product> q = list;
        if (!string.IsNullOrEmpty(supplier)) q = q.Where(p => p.Supplier == supplier);
        foreach (var w in (query ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries))
            q = q.Where(p => string.Join(" ", p.Article, p.Name, p.Unit, p.Supplier, p.Manufacturer, p.Category, p.Description)
                               .Contains(w, StringComparison.CurrentCultureIgnoreCase));
        if (sort == 1) q = q.OrderBy(p => p.Stock);
        else if (sort == 2) q = q.OrderByDescending(p => p.Stock);
        return q.ToList();
    }

    public static List<string> Suppliers()
    {
        using var c = Open();
        using var r = Cmd(c, "SELECT DISTINCT supplier FROM products ORDER BY 1").ExecuteReader();
        var l = new List<string>();
        while (r.Read()) l.Add(r.GetString(0));
        return l;
    }

    public static void SaveProduct(Product p, bool isNew)
    {
        using var c = Open();
        if (isNew)
        {
            if (Convert.ToInt64(Cmd(c, "SELECT COUNT(*) FROM products WHERE article=$0", p.Article).ExecuteScalar()) > 0)
                throw new InvalidOperationException("Товар с таким артикулом уже существует");
            Cmd(c, "INSERT INTO products VALUES($0,$1,$2,$3,$4,$5,$6,$7,$8,$9,$10)", p.Article, p.Name, p.Unit, (double)p.Price, p.Supplier, p.Manufacturer, p.Category, p.Discount, p.Stock, p.Description, p.Photo).ExecuteNonQuery();
        }
        else
            Cmd(c, "UPDATE products SET name=$1,unit=$2,price=$3,supplier=$4,manufacturer=$5,category=$6,discount=$7,stock=$8,description=$9,photo=$10 WHERE article=$0",
                p.Article, p.Name, p.Unit, (double)p.Price, p.Supplier, p.Manufacturer, p.Category, p.Discount, p.Stock, p.Description, p.Photo).ExecuteNonQuery();
    }

    public static void DeleteProduct(Product p)
    {
        using var c = Open();
        if (Convert.ToInt64(Cmd(c, "SELECT COUNT(*) FROM order_items WHERE article=$0", p.Article).ExecuteScalar()) > 0)
            throw new InvalidOperationException("Товар нельзя удалить: он присутствует в заказах.");
        Cmd(c, "DELETE FROM products WHERE article=$0", p.Article).ExecuteNonQuery();
        if (p.Photo != null && p.Photo.StartsWith("u_"))
        {
            try { File.Delete(Path.Combine(ImagesDir, p.Photo)); } catch { }
        }
    }

    // ---------- заказы ----------
    public static List<Pickup> Pickups()
    {
        using var c = Open();
        using var r = Cmd(c, "SELECT id,address FROM pickup ORDER BY id").ExecuteReader();
        var l = new List<Pickup>();
        while (r.Read()) l.Add(new Pickup(r.GetInt32(0), r.GetString(1)));
        return l;
    }

    public static List<string> Clients()
    {
        using var c = Open();
        using var r = Cmd(c, "SELECT fio FROM users ORDER BY fio").ExecuteReader();
        var l = new List<string>();
        while (r.Read()) l.Add(r.GetString(0));
        return l;
    }

    public static List<Order> Orders()
    {
        var list = new List<Order>();
        using var c = Open();
        using (var r = Cmd(c, "SELECT o.id,IFNULL(o.date_order,''),IFNULL(o.date_delivery,''),IFNULL(o.pickup_id,0),IFNULL(p.address,''),o.client,IFNULL(o.code,''),o.status FROM orders o LEFT JOIN pickup p ON p.id=o.pickup_id ORDER BY o.id").ExecuteReader())
            while (r.Read())
                list.Add(new Order { Id = r.GetInt32(0), DateOrder = r.GetString(1), DateDelivery = r.GetString(2), PickupId = r.GetInt32(3), Address = r.GetString(4), Client = r.GetString(5), Code = r.GetString(6), Status = r.GetString(7) });
        foreach (var o in list)
        {
            using var r = Cmd(c, "SELECT oi.article,p.name,oi.qty,p.price,p.discount FROM order_items oi JOIN products p ON p.article=oi.article WHERE oi.order_id=$0", o.Id).ExecuteReader();
            while (r.Read())
                o.Items.Add(new OrderItem { Article = r.GetString(0), Name = r.GetString(1), Qty = r.GetInt32(2), Price = (decimal)r.GetDouble(3), Discount = r.GetInt32(4) });
        }
        return list;
    }

    public static void SaveOrder(Order o, bool isNew)
    {
        using var c = Open();
        Cmd(c, "BEGIN").ExecuteNonQuery();
        try
        {
        if (isNew)
        {
            Cmd(c, "INSERT INTO orders(date_order,date_delivery,pickup_id,client,code,status) VALUES($0,$1,$2,$3,$4,$5)", o.DateOrder, o.DateDelivery, o.PickupId, o.Client, o.Code, o.Status).ExecuteNonQuery();
            o.Id = Convert.ToInt32(Cmd(c, "SELECT last_insert_rowid()").ExecuteScalar());
        }
        else
            Cmd(c, "UPDATE orders SET date_order=$1,date_delivery=$2,pickup_id=$3,client=$4,code=$5,status=$6 WHERE id=$0", o.Id, o.DateOrder, o.DateDelivery, o.PickupId, o.Client, o.Code, o.Status).ExecuteNonQuery();
        Cmd(c, "DELETE FROM order_items WHERE order_id=$0", o.Id).ExecuteNonQuery();
        foreach (var i in o.Items) Cmd(c, "INSERT INTO order_items VALUES($0,$1,$2)", o.Id, i.Article, i.Qty).ExecuteNonQuery();
        Cmd(c, "COMMIT").ExecuteNonQuery();
        }
        catch { Cmd(c, "ROLLBACK").ExecuteNonQuery(); throw; }
    }

    public static void DeleteOrder(int id)
    {
        using var c = Open();
        Cmd(c, "DELETE FROM orders WHERE id=$0", id).ExecuteNonQuery();
    }

    // ---------- классы для чтения seed.json ----------
    class Seed
    {
        public List<SU> Users { get; set; } = new();
        public List<string> Pickup { get; set; } = new();
        public List<SP> Products { get; set; } = new();
        public List<SO> Orders { get; set; } = new();
    }
    class SU { public string Role { get; set; } = ""; public string Fio { get; set; } = ""; public string Login { get; set; } = ""; public string Password { get; set; } = ""; }
    class SP
    {
        public string Article { get; set; } = ""; public string Name { get; set; } = ""; public string Unit { get; set; } = "";
        public double Price { get; set; } public string Supplier { get; set; } = ""; public string Manufacturer { get; set; } = "";
        public string Category { get; set; } = ""; public int Discount { get; set; } public int Stock { get; set; }
        public string Description { get; set; } = ""; public string? Photo { get; set; }
    }
    class SI { public string Article { get; set; } = ""; public int Qty { get; set; } }
    class SO
    {
        public int Id { get; set; }
        public List<SI> Items { get; set; } = new();
        [JsonPropertyName("date_order")] public string DateOrder { get; set; } = "";
        [JsonPropertyName("date_delivery")] public string DateDelivery { get; set; } = "";
        [JsonPropertyName("pickup_id")] public int PickupId { get; set; }
        public string Client { get; set; } = ""; public string Code { get; set; } = ""; public string Status { get; set; } = "";
    }
}
