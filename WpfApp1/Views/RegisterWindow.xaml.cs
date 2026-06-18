using System.Windows;

namespace WpfApp1.Views;

public partial class RegisterWindow : Window
{
    private readonly Database _db = new();

    public RegisterWindow()
    {
        InitializeComponent();
    }

    private void Register_Click(object sender, RoutedEventArgs e)
    {
        var login = TxtLogin.Text.Trim();
        var pass = TxtPassword.Password;
        var confirm = TxtConfirm.Password;
        if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(pass))
        { ShowError("Введіть логін та пароль."); return; }
        if (pass != confirm)
        { ShowError("Паролі не збігаються."); return; }
        if (pass.Length < 4)
        { ShowError("Пароль має бути не менше 4 символів."); return; }
        if (!_db.RegisterUser(login, pass))
        { ShowError("Користувач з таким логіном вже існує."); return; }
        DialogResult = true;
    }

    private void ShowError(string msg)
    {
        TxtError.Text = msg;
        TxtError.Visibility = Visibility.Visible;
    }
}
