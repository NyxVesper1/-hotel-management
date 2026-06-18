using System.Windows;

namespace WpfApp1.Views;

public partial class LoginWindow : Window
{
    private readonly Database _db = new();
    public UserAccount? Account { get; private set; }

    public LoginWindow()
    {
        InitializeComponent();
    }

    private void Login_Click(object sender, RoutedEventArgs e)
    {
        var login = TxtLogin.Text.Trim();
        var password = TxtPassword.Password;
        if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
        {
            TxtError.Text = "Введіть логін та пароль.";
            TxtError.Visibility = Visibility.Visible;
            return;
        }

        var account = _db.LoginUser(login, password);
        if (account == null)
        {
            TxtError.Text = "Невірний логін або пароль.";
            TxtError.Visibility = Visibility.Visible;
            return;
        }

        Account = account;
        DialogResult = true;
    }

    private void Register_Click(object sender, RoutedEventArgs e)
    {
        var reg = new RegisterWindow();
        if (reg.ShowDialog() == true)
            MessageBox.Show("Реєстрацію успішно завершено!\nТепер увійдіть за своїм логіном.", "Готово");
    }
}
