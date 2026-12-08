using System.Windows;

namespace Shop;

public partial class LoginWindow : Window
{
    public LoginWindow()
    {
        InitializeComponent();
        Ui.Setup(this);
        Session.Reset();
        Loaded += (_, _) => LoginBox.Focus();
    }

    void Login_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(LoginBox.Text) || PassBox.Password.Length == 0)
        {
            ShowError("Введите логин и пароль");
            return;
        }
        try
        {
            if (!Db.Login(LoginBox.Text, PassBox.Password)) { ShowError("Неверный логин или пароль"); return; }
        }
        catch (Exception ex) { ShowError("Ошибка базы данных: " + ex.Message); return; }
        OpenMain();
    }

    void Guest_Click(object sender, RoutedEventArgs e)
    {
        Session.Reset();
        OpenMain();
    }

    void ShowError(string msg)
    {
        Err.Text = msg;
        Err.Visibility = Visibility.Visible;
    }

    void OpenMain()
    {
        var w = new MainWindow();
        Application.Current.MainWindow = w;
        w.Show();
        Close();
    }
}
