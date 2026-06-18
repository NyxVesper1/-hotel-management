using System.Windows;
using System.Windows.Controls;

namespace WpfApp1.Views;

public partial class UserDialog : Window
{
    public string NewLogin { get; private set; } = "";
    public string NewPassword { get; private set; } = "";
    public string NewRole { get; private set; } = "";

    private readonly User? _edit;

    public UserDialog(User? user = null)
    {
        InitializeComponent();
        _edit = user;

        if (user != null)
        {
            Title = "Редагувати користувача";
            TxtLogin.Text = user.Login;
            TxtPasswordHint.Visibility = Visibility.Visible;
            foreach (ComboBoxItem item in CboRole.Items)
                if (item.Content.ToString() == user.Role)
                    CboRole.SelectedItem = item;
        }
        else
        {
            CboRole.SelectedIndex = 0;
        }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var login = TxtLogin.Text.Trim();
        var pass = TxtPassword.Password;

        if (string.IsNullOrEmpty(login))
        {
            ShowError("Введіть логін.");
            return;
        }
        if (_edit == null && string.IsNullOrEmpty(pass))
        {
            ShowError("Введіть пароль.");
            return;
        }

        NewLogin = login;
        NewPassword = pass;
        NewRole = ((ComboBoxItem)CboRole.SelectedItem).Content.ToString()!;
        DialogResult = true;
    }

    private void ShowError(string msg)
    {
        TxtError.Text = msg;
        TxtError.Visibility = Visibility.Visible;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
