using System.Windows;
using System.Windows.Controls;

namespace WpfApp1.Views;

public partial class RoomDialog : Window
{
    public Room? Room { get; private set; }
    private readonly Room? _edit;

    public RoomDialog(Room? room = null)
    {
        InitializeComponent();
        _edit = room;
        if (room != null)
        {
            TxtNumber.Text = room.Number;
            TxtPrice.Text = room.Price.ToString();
            foreach (ComboBoxItem item in CboType.Items)
                if (item.Content.ToString() == room.Type)
                    CboType.SelectedItem = item;
        }
        else CboType.SelectedIndex = 0;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TxtNumber.Text))
        { MessageBox.Show("Введіть номер кімнати."); return; }
        if (!decimal.TryParse(TxtPrice.Text, out decimal price) || price <= 0)
        { MessageBox.Show("Введіть коректну ціну."); return; }

        Room = new Room
        {
            Id = _edit?.Id ?? 0,
            Number = TxtNumber.Text.Trim(),
            Type = (CboType.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "Одномісний",
            Price = price,
            Status = _edit?.Status ?? "Вільний"
        };
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
