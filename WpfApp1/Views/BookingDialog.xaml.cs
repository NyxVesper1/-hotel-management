using System.Windows;
using System.Windows.Controls;

namespace WpfApp1.Views;

public partial class BookingDialog : Window
{
    public Booking? Booking { get; private set; }

    public BookingDialog(List<Room> freeRooms, List<Guest> guests)
    {
        InitializeComponent();
        CboRoom.ItemsSource = freeRooms;
        CboGuest.ItemsSource = guests;
        DpIn.DisplayDateStart = DateTime.Today;
        DpOut.DisplayDateStart = DateTime.Today.AddDays(1);
        DpIn.SelectedDate = DateTime.Today;
        DpOut.SelectedDate = DateTime.Today.AddDays(1);
    }

    private void CboRoom_Changed(object sender, SelectionChangedEventArgs e) => UpdateTotal();

    private void Dates_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (DpIn.SelectedDate is DateTime ci)
        {
            if (ci.Date < DateTime.Today)
            {
                DpIn.SelectedDate = DateTime.Today;
                ci = DateTime.Today;
            }
            var minOut = ci.Date.AddDays(1);
            DpOut.DisplayDateStart = minOut;
            if (DpOut.SelectedDate is not DateTime co || co <= ci)
                DpOut.SelectedDate = minOut;
        }
        UpdateTotal();
    }

    private void UpdateTotal()
    {
        if (CboRoom.SelectedItem is Room room &&
            DpIn.SelectedDate is DateTime ci &&
            DpOut.SelectedDate is DateTime co && co > ci)
        {
            int nights = (co - ci).Days;
            decimal total = room.Price * nights;
            TxtTotal.Text = $"Вартість: {total:N0} грн ({nights} ніч × {room.Price:N0} грн)";
        }
        else TxtTotal.Text = "";
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (CboGuest.SelectedItem is not Guest guest)
        { MessageBox.Show("Оберіть гостя."); return; }
        if (CboRoom.SelectedItem is not Room room)
        { MessageBox.Show("Оберіть кімнату."); return; }
        if (DpIn.SelectedDate is not DateTime ci ||
            DpOut.SelectedDate is not DateTime co || ci >= co)
        { MessageBox.Show("Вкажіть коректні дати."); return; }
        if (ci.Date < DateTime.Today)
        { MessageBox.Show("Дата заїзду не може бути в минулому."); return; }

        Booking = new Booking
        {
            RoomId = room.Id,
            GuestId = guest.Id,
            CheckIn = ci.ToString("yyyy-MM-dd"),
            CheckOut = co.ToString("yyyy-MM-dd"),
            TotalPrice = room.Price * (co - ci).Days,
            RoomNumber = room.Number,
            GuestName = guest.FullName
        };
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
