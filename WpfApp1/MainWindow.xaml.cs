using System.Windows;
using WpfApp1.Views;

namespace WpfApp1;

public partial class MainWindow : Window
{
    private readonly Database _db = new();
    private readonly UserAccount _account;
    private readonly bool _isUser;

    public MainWindow(UserAccount account)
    {
        InitializeComponent();
        _account = account;
        _isUser = account.Role == "Користувач";
        ApplyRole();
        LoadAll();
    }

    private void ApplyRole()
    {
        TxtRole.Text = $"Роль: {_account.Role}  |  {_account.Login}";

        if (_isUser)
        {
            BtnAddRoom.Visibility = Visibility.Collapsed;
            BtnEditRoom.Visibility = Visibility.Collapsed;
            BtnDeleteRoom.Visibility = Visibility.Collapsed;
            TabBookings.Visibility = Visibility.Visible;
            BtnAddBooking.Visibility = Visibility.Collapsed;
            BtnUserBook.Visibility = Visibility.Visible;
            BtnConfirmCheckIn.Visibility = Visibility.Collapsed;
        }
        else if (_account.Role == "Менеджер")
        {
            BtnAddRoom.Visibility = Visibility.Collapsed;
            BtnEditRoom.Visibility = Visibility.Collapsed;
            BtnDeleteRoom.Visibility = Visibility.Collapsed;
            TabGuests.Visibility = Visibility.Visible;
            TabBookings.Visibility = Visibility.Visible;
            BtnConfirmCheckIn.Visibility = Visibility.Visible;
        }
        else if (_account.Role == "Адміністратор")
        {
            TabGuests.Visibility = Visibility.Visible;
            TabBookings.Visibility = Visibility.Visible;
            TabUsers.Visibility = Visibility.Visible;
            BtnConfirmCheckIn.Visibility = Visibility.Visible;
        }
    }

    private void LoadAll()
    {
        GridRooms.ItemsSource = _db.GetRooms();
        GridGuests.ItemsSource = _db.GetGuests();
        GridBookings.ItemsSource = _isUser
            ? _db.GetBookings(_account.Id)
            : _db.GetBookings();
        GridUsers.ItemsSource = _db.GetUsers();
    }

    private int? EnsureUserGuest()
    {
        var guestId = _db.GetUserGuestId(_account.Id);
        if (guestId != null) return guestId;

        var dlg = new GuestDialog();
        dlg.Title = "Ваші дані для бронювання";
        if (dlg.ShowDialog() != true || dlg.Guest == null) return null;

        var newId = _db.AddGuestAndReturnId(dlg.Guest);
        _db.LinkUserGuest(_account.Id, newId);
        return newId;
    }

    private void AddRoom_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new RoomDialog();
        if (dlg.ShowDialog() == true)
        { _db.AddRoom(dlg.Room!); LoadAll(); }
    }

    private void EditRoom_Click(object sender, RoutedEventArgs e)
    {
        if (GridRooms.SelectedItem is not Room room)
        { MessageBox.Show("Оберіть кімнату."); return; }
        var dlg = new RoomDialog(room);
        if (dlg.ShowDialog() == true)
        { _db.UpdateRoom(dlg.Room!); LoadAll(); }
    }

    private void DeleteRoom_Click(object sender, RoutedEventArgs e)
    {
        if (GridRooms.SelectedItem is not Room room) { MessageBox.Show("Оберіть кімнату."); return; }
        if (MessageBox.Show($"Видалити кімнату №{room.Number}?", "Підтвердження",
            MessageBoxButton.YesNo) == MessageBoxResult.Yes)
        { _db.DeleteRoom(room.Id); LoadAll(); }
    }

    private void AddGuest_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new GuestDialog();
        if (dlg.ShowDialog() == true)
        { _db.AddGuest(dlg.Guest!); LoadAll(); }
    }

    private void EditGuest_Click(object sender, RoutedEventArgs e)
    {
        if (GridGuests.SelectedItem is not Guest guest)
        { MessageBox.Show("Оберіть гостя."); return; }
        var dlg = new GuestDialog(guest);
        if (dlg.ShowDialog() == true)
        { _db.UpdateGuest(dlg.Guest!); LoadAll(); }
    }

    private void DeleteGuest_Click(object sender, RoutedEventArgs e)
    {
        if (GridGuests.SelectedItem is not Guest guest) { MessageBox.Show("Оберіть гостя."); return; }
        if (MessageBox.Show($"Видалити гостя {guest.FullName}?", "Підтвердження",
            MessageBoxButton.YesNo) == MessageBoxResult.Yes)
        { _db.DeleteGuest(guest.Id); LoadAll(); }
    }

    private void AddBooking_Click(object sender, RoutedEventArgs e)
    {
        var freeRooms = _db.GetFreeRooms();
        var guests = _db.GetGuests();
        if (freeRooms.Count == 0) { MessageBox.Show("Немає вільних кімнат."); return; }
        if (guests.Count == 0) { MessageBox.Show("Спочатку додайте гостя."); return; }

        var dlg = new BookingDialog(freeRooms, guests);
        if (dlg.ShowDialog() == true && dlg.Booking != null)
        {
            try
            {
                _db.AddBooking(dlg.Booking, pendingApproval: false);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show(ex.Message);
                return;
            }
            LoadAll();
        }
    }

    private void UserBook_Click(object sender, RoutedEventArgs e)
    {
        var guestId = EnsureUserGuest();
        if (guestId == null) return;

        var guest = _db.GetGuest(guestId.Value);
        if (guest == null) return;

        var freeRooms = _db.GetFreeRooms();
        if (freeRooms.Count == 0) { MessageBox.Show("Немає вільних кімнат."); return; }

        var dlg = new UserBookingDialog(freeRooms, guest.FullName);
        if (dlg.ShowDialog() != true || dlg.Booking == null) return;

        dlg.Booking.GuestId = guestId.Value;
        dlg.Booking.GuestName = guest.FullName;
        dlg.Booking.UserId = _account.Id;
        try
        {
            _db.AddBooking(dlg.Booking, pendingApproval: true);
        }
        catch (InvalidOperationException ex)
        {
            MessageBox.Show(ex.Message);
            return;
        }
        MessageBox.Show("Заявку надіслано!\nОчікуйте підтвердження заселення менеджером або адміністратором.", "Готово");
        LoadAll();
    }

    private void ConfirmCheckIn_Click(object sender, RoutedEventArgs e)
    {
        if (GridBookings.SelectedItem is not Booking b)
        { MessageBox.Show("Оберіть бронювання."); return; }
        if (b.Status != "Очікує")
        { MessageBox.Show("Це бронювання вже підтверджено або не потребує підтвердження."); return; }

        if (MessageBox.Show($"Підтвердити заселення: {b.GuestName}, кімната №{b.RoomNumber}?",
            "Підтвердження", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;

        _db.ConfirmCheckIn(b.Id);
        MessageBox.Show("Заселення підтверджено. Кімната позначена як «Зайнятий».", "Готово");
        LoadAll();
    }

    private void DeleteBooking_Click(object sender, RoutedEventArgs e)
    {
        if (GridBookings.SelectedItem is not Booking b) { MessageBox.Show("Оберіть бронювання."); return; }

        if (_isUser)
        {
            if (b.Status != "Очікує")
            { MessageBox.Show("Можна скасувати лише заявку, що очікує підтвердження."); return; }
            if (b.UserId != _account.Id)
            { MessageBox.Show("Це не ваше бронювання."); return; }
        }

        if (MessageBox.Show("Скасувати бронювання?", "Підтвердження",
            MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;

        _db.DeleteBooking(b.Id, b.RoomId);
        LoadAll();
    }

    private void AddUser_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new UserDialog();
        if (dlg.ShowDialog() == true)
        {
            _db.AddUser(dlg.NewLogin, dlg.NewPassword, dlg.NewRole);
            LoadAll();
        }
    }

    private void EditUser_Click(object sender, RoutedEventArgs e)
    {
        if (GridUsers.SelectedItem is not User u) { MessageBox.Show("Оберіть користувача."); return; }

        var dlg = new UserDialog(u);
        if (dlg.ShowDialog() != true) return;

        var err = _db.UpdateUser(u.Id, dlg.NewLogin, dlg.NewPassword, dlg.NewRole);
        if (err != null) MessageBox.Show(err);
        else LoadAll();
    }

    private void DeleteUser_Click(object sender, RoutedEventArgs e)
    {
        if (GridUsers.SelectedItem is not User u) { MessageBox.Show("Оберіть користувача."); return; }
        if (u.Role == "Адміністратор")
        { MessageBox.Show("Не можна видалити адміністратора."); return; }
        if (MessageBox.Show($"Видалити користувача {u.Login}?", "Підтвердження",
            MessageBoxButton.YesNo) == MessageBoxResult.Yes)
        { _db.DeleteUser(u.Id); LoadAll(); }
    }

    private void Logout_Click(object sender, RoutedEventArgs e)
    {
        Application.Current.ShutdownMode = ShutdownMode.OnExplicitShutdown;
        Close();
        var loginWnd = new LoginWindow();
        if (loginWnd.ShowDialog() == true)
        {
            Application.Current.ShutdownMode = ShutdownMode.OnLastWindowClose;
            new MainWindow(loginWnd.Account!).Show();
        }
        else Application.Current.Shutdown();
    }
}
