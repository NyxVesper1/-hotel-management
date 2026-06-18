using System.Windows;

namespace WpfApp1.Views;

public partial class GuestDialog : Window
{
    public Guest? Guest { get; private set; }
    private readonly Guest? _edit;

    public GuestDialog(Guest? guest = null)
    {
        InitializeComponent();
        _edit = guest;
        if (guest != null)
        {
            TxtName.Text = guest.FullName;
            TxtPassport.Text = guest.Passport;
            TxtPhone.Text = guest.Phone;
        }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TxtName.Text))
        { MessageBox.Show("Введіть ПІБ."); return; }
        if (string.IsNullOrWhiteSpace(TxtPassport.Text))
        { MessageBox.Show("Введіть номер паспорта."); return; }

        Guest = new Guest
        {
            Id = _edit?.Id ?? 0,
            FullName = TxtName.Text.Trim(),
            Passport = TxtPassport.Text.Trim(),
            Phone = TxtPhone.Text.Trim()
        };
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
