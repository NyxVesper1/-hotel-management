using System.IO;
using Microsoft.Data.Sqlite;

namespace WpfApp1;

public class UserAccount
{
    public int Id { get; set; }
    public string Login { get; set; } = "";
    public string Role { get; set; } = "";
}

public class User
{
    public int Id { get; set; }
    public string Login { get; set; } = "";
    public string Role { get; set; } = "";
}

public class Room
{
    public int Id { get; set; }
    public string Number { get; set; } = "";
    public string Type { get; set; } = "";
    public decimal Price { get; set; }
    public string Status { get; set; } = "Вільний";
    public override string ToString() => $"№{Number} — {Type} ({Price} грн)";
}

public class Guest
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string Passport { get; set; } = "";
    public string Phone { get; set; } = "";
}

public class Booking
{
    public int Id { get; set; }
    public int RoomId { get; set; }
    public int GuestId { get; set; }
    public int? UserId { get; set; }
    public string CheckIn { get; set; } = "";
    public string CheckOut { get; set; } = "";
    public decimal TotalPrice { get; set; }
    public string Status { get; set; } = "Заселено";
    public string RoomNumber { get; set; } = "";
    public string GuestName { get; set; } = "";
}

public class Database
{
    private readonly string _conn;

    public Database()
    {
        var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
        string dbPath = "";
        while (dir != null)
        {
            string candidate = Path.Combine(dir.FullName, "hotel.db");
            if (File.Exists(candidate)) { dbPath = candidate; break; }
            dir = dir.Parent;
        }
        if (string.IsNullOrEmpty(dbPath))
            dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "hotel.db");

        _conn = $"Data Source={dbPath}";
        Initialize();
    }

    private SqliteConnection Open()
    {
        var c = new SqliteConnection(_conn);
        c.Open();
        return c;
    }

    private void Initialize()
    {
        using var c = Open();
        var cmd = c.CreateCommand();
        cmd.CommandText = @"
            CREATE TABLE IF NOT EXISTS users (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                login TEXT NOT NULL UNIQUE,
                password TEXT NOT NULL,
                role TEXT NOT NULL,
                guest_id INTEGER
            );
            CREATE TABLE IF NOT EXISTS rooms (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                number TEXT NOT NULL,
                type TEXT NOT NULL,
                price REAL NOT NULL,
                status TEXT NOT NULL DEFAULT 'Вільний'
            );
            CREATE TABLE IF NOT EXISTS guests (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                full_name TEXT NOT NULL,
                passport TEXT NOT NULL,
                phone TEXT
            );
            CREATE TABLE IF NOT EXISTS bookings (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                room_id INTEGER NOT NULL,
                guest_id INTEGER NOT NULL,
                check_in TEXT NOT NULL,
                check_out TEXT NOT NULL,
                total_price REAL NOT NULL,
                status TEXT NOT NULL DEFAULT 'Заселено',
                user_id INTEGER
            );";
        cmd.ExecuteNonQuery();

        AddColumnIfMissing(c, "users", "guest_id", "INTEGER");
        AddColumnIfMissing(c, "bookings", "status", "TEXT NOT NULL DEFAULT 'Заселено'");
        AddColumnIfMissing(c, "bookings", "user_id", "INTEGER");

        var checkUsers = c.CreateCommand();
        checkUsers.CommandText = "SELECT COUNT(*) FROM users";
        if ((long)checkUsers.ExecuteScalar()! == 0)
        {
            var seed = c.CreateCommand();
            seed.CommandText = @"
                INSERT INTO users (login, password, role) VALUES
                ('user', 'user', 'Користувач'),
                ('manager', 'manager', 'Менеджер'),
                ('admin', 'admin', 'Адміністратор');";
            seed.ExecuteNonQuery();
        }

        var accounts = new[] { ("user", "user"), ("manager", "manager"), ("admin", "admin") };
        foreach (var (login, pass) in accounts)
        {
            var fix = c.CreateCommand();
            fix.CommandText = "UPDATE users SET password=$p WHERE login=$l AND password LIKE 'pbkdf2:%'";
            fix.Parameters.AddWithValue("$p", pass);
            fix.Parameters.AddWithValue("$l", login);
            fix.ExecuteNonQuery();
        }

        var checkRooms = c.CreateCommand();
        checkRooms.CommandText = "SELECT COUNT(*) FROM rooms";
        if ((long)checkRooms.ExecuteScalar()! == 0)
        {
            var seed = c.CreateCommand();
            seed.CommandText = @"
                INSERT INTO rooms (number, type, price, status) VALUES
                ('101', 'Одномісний', 800, 'Вільний'),
                ('102', 'Одномісний', 800, 'Вільний'),
                ('201', 'Двомісний', 1200, 'Вільний');";
            seed.ExecuteNonQuery();
        }
    }

    private static void AddColumnIfMissing(SqliteConnection c, string table, string column, string definition)
    {
        var check = c.CreateCommand();
        check.CommandText = $"PRAGMA table_info({table})";
        using var r = check.ExecuteReader();
        while (r.Read())
            if (r.GetString(1) == column) return;

        var alter = c.CreateCommand();
        alter.CommandText = $"ALTER TABLE {table} ADD COLUMN {column} {definition}";
        alter.ExecuteNonQuery();
    }

    public UserAccount? LoginUser(string login, string password)
    {
        using var c = Open();
        var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT id, login, role FROM users WHERE login=$l AND password=$p";
        cmd.Parameters.AddWithValue("$l", login);
        cmd.Parameters.AddWithValue("$p", password);
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        return new UserAccount { Id = r.GetInt32(0), Login = r.GetString(1), Role = r.GetString(2) };
    }

    public bool RegisterUser(string login, string password)
    {
        using var c = Open();
        var check = c.CreateCommand();
        check.CommandText = "SELECT COUNT(*) FROM users WHERE login=$l";
        check.Parameters.AddWithValue("$l", login);
        if ((long)check.ExecuteScalar()! > 0) return false;

        var cmd = c.CreateCommand();
        cmd.CommandText = "INSERT INTO users (login, password, role) VALUES ($l, $p, 'Користувач')";
        cmd.Parameters.AddWithValue("$l", login);
        cmd.Parameters.AddWithValue("$p", password);
        cmd.ExecuteNonQuery();
        return true;
    }

    public List<User> GetUsers()
    {
        var list = new List<User>();
        using var c = Open();
        var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT id, login, role FROM users ORDER BY role, login";
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new User { Id = r.GetInt32(0), Login = r.GetString(1), Role = r.GetString(2) });
        return list;
    }

    public void AddUser(string login, string password, string role)
    {
        using var c = Open();
        var cmd = c.CreateCommand();
        cmd.CommandText = "INSERT OR IGNORE INTO users (login, password, role) VALUES ($l, $p, $r)";
        cmd.Parameters.AddWithValue("$l", login);
        cmd.Parameters.AddWithValue("$p", password);
        cmd.Parameters.AddWithValue("$r", role);
        cmd.ExecuteNonQuery();
    }

    public string? UpdateUser(int id, string login, string password, string role)
    {
        if (LoginExists(login, id)) return "Користувач з таким логіном вже існує.";

        using var c = Open();
        var cmd = c.CreateCommand();
        if (string.IsNullOrEmpty(password))
        {
            cmd.CommandText = "UPDATE users SET login=$l, role=$r WHERE id=$id";
            cmd.Parameters.AddWithValue("$l", login);
            cmd.Parameters.AddWithValue("$r", role);
        }
        else
        {
            cmd.CommandText = "UPDATE users SET login=$l, password=$p, role=$r WHERE id=$id";
            cmd.Parameters.AddWithValue("$l", login);
            cmd.Parameters.AddWithValue("$p", password);
            cmd.Parameters.AddWithValue("$r", role);
        }
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
        return null;
    }

    private bool LoginExists(string login, int? excludeId = null)
    {
        using var c = Open();
        var cmd = c.CreateCommand();
        cmd.CommandText = excludeId == null
            ? "SELECT COUNT(*) FROM users WHERE login=$l"
            : "SELECT COUNT(*) FROM users WHERE login=$l AND id<>$id";
        cmd.Parameters.AddWithValue("$l", login);
        if (excludeId != null) cmd.Parameters.AddWithValue("$id", excludeId.Value);
        return (long)cmd.ExecuteScalar()! > 0;
    }

    public void DeleteUser(int id)
    {
        using var c = Open();
        var cmd = c.CreateCommand();
        cmd.CommandText = "DELETE FROM users WHERE id=$id";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    public int? GetUserGuestId(int userId)
    {
        using var c = Open();
        var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT guest_id FROM users WHERE id=$id";
        cmd.Parameters.AddWithValue("$id", userId);
        var val = cmd.ExecuteScalar();
        return val is long l ? (int)l : val is int i ? i : null;
    }

    public void LinkUserGuest(int userId, int guestId)
    {
        using var c = Open();
        var cmd = c.CreateCommand();
        cmd.CommandText = "UPDATE users SET guest_id=$g WHERE id=$id";
        cmd.Parameters.AddWithValue("$g", guestId);
        cmd.Parameters.AddWithValue("$id", userId);
        cmd.ExecuteNonQuery();
    }

    public List<Room> GetRooms()
    {
        var list = new List<Room>();
        using var c = Open();
        var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT id, number, type, price, status FROM rooms ORDER BY number";
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new Room { Id = r.GetInt32(0), Number = r.GetString(1), Type = r.GetString(2), Price = r.GetDecimal(3), Status = r.GetString(4) });
        return list;
    }

    public List<Room> GetFreeRooms()
    {
        var list = new List<Room>();
        using var c = Open();
        var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT id, number, type, price, status FROM rooms WHERE status='Вільний' ORDER BY number";
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new Room { Id = r.GetInt32(0), Number = r.GetString(1), Type = r.GetString(2), Price = r.GetDecimal(3), Status = r.GetString(4) });
        return list;
    }

    public void AddRoom(Room room)
    {
        using var c = Open();
        var cmd = c.CreateCommand();
        cmd.CommandText = "INSERT INTO rooms (number, type, price, status) VALUES ($n, $t, $p, $s)";
        cmd.Parameters.AddWithValue("$n", room.Number);
        cmd.Parameters.AddWithValue("$t", room.Type);
        cmd.Parameters.AddWithValue("$p", room.Price);
        cmd.Parameters.AddWithValue("$s", room.Status);
        cmd.ExecuteNonQuery();
    }

    public void UpdateRoom(Room room)
    {
        using var c = Open();
        var cmd = c.CreateCommand();
        cmd.CommandText = "UPDATE rooms SET number=$n, type=$t, price=$p, status=$s WHERE id=$id";
        cmd.Parameters.AddWithValue("$n", room.Number);
        cmd.Parameters.AddWithValue("$t", room.Type);
        cmd.Parameters.AddWithValue("$p", room.Price);
        cmd.Parameters.AddWithValue("$s", room.Status);
        cmd.Parameters.AddWithValue("$id", room.Id);
        cmd.ExecuteNonQuery();
    }

    public void DeleteRoom(int id)
    {
        using var c = Open();
        var cmd = c.CreateCommand();
        cmd.CommandText = "DELETE FROM rooms WHERE id=$id";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    public List<Guest> GetGuests()
    {
        var list = new List<Guest>();
        using var c = Open();
        var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT id, full_name, passport, phone FROM guests ORDER BY full_name";
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new Guest { Id = r.GetInt32(0), FullName = r.GetString(1), Passport = r.GetString(2), Phone = r.IsDBNull(3) ? "" : r.GetString(3) });
        return list;
    }

    public Guest? GetGuest(int id)
    {
        using var c = Open();
        var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT id, full_name, passport, phone FROM guests WHERE id=$id";
        cmd.Parameters.AddWithValue("$id", id);
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        return new Guest { Id = r.GetInt32(0), FullName = r.GetString(1), Passport = r.GetString(2), Phone = r.IsDBNull(3) ? "" : r.GetString(3) };
    }

    public void AddGuest(Guest g)
    {
        using var c = Open();
        var cmd = c.CreateCommand();
        cmd.CommandText = "INSERT INTO guests (full_name, passport, phone) VALUES ($n, $p, $ph)";
        cmd.Parameters.AddWithValue("$n", g.FullName);
        cmd.Parameters.AddWithValue("$p", g.Passport);
        cmd.Parameters.AddWithValue("$ph", g.Phone);
        cmd.ExecuteNonQuery();
    }

    public int AddGuestAndReturnId(Guest g)
    {
        using var c = Open();
        var cmd = c.CreateCommand();
        cmd.CommandText = "INSERT INTO guests (full_name, passport, phone) VALUES ($n, $p, $ph); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$n", g.FullName);
        cmd.Parameters.AddWithValue("$p", g.Passport);
        cmd.Parameters.AddWithValue("$ph", g.Phone);
        return (int)(long)cmd.ExecuteScalar()!;
    }

    public void UpdateGuest(Guest g)
    {
        using var c = Open();
        var cmd = c.CreateCommand();
        cmd.CommandText = "UPDATE guests SET full_name=$n, passport=$p, phone=$ph WHERE id=$id";
        cmd.Parameters.AddWithValue("$n", g.FullName);
        cmd.Parameters.AddWithValue("$p", g.Passport);
        cmd.Parameters.AddWithValue("$ph", g.Phone);
        cmd.Parameters.AddWithValue("$id", g.Id);
        cmd.ExecuteNonQuery();
    }

    public void DeleteGuest(int id)
    {
        using var c = Open();
        var cmd = c.CreateCommand();
        cmd.CommandText = "DELETE FROM guests WHERE id=$id";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    public List<Booking> GetBookings(int? forUserId = null)
    {
        var list = new List<Booking>();
        using var c = Open();
        var cmd = c.CreateCommand();
        cmd.CommandText = @"
            SELECT b.id, b.room_id, b.guest_id, b.user_id, b.check_in, b.check_out, b.total_price, b.status,
                   r.number, g.full_name
            FROM bookings b
            JOIN rooms r ON r.id = b.room_id
            JOIN guests g ON g.id = b.guest_id";
        if (forUserId != null)
        {
            cmd.CommandText += " WHERE b.user_id=$uid";
            cmd.Parameters.AddWithValue("$uid", forUserId.Value);
        }
        cmd.CommandText += " ORDER BY b.check_in DESC";
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new Booking
            {
                Id = r.GetInt32(0), RoomId = r.GetInt32(1), GuestId = r.GetInt32(2),
                UserId = r.IsDBNull(3) ? null : r.GetInt32(3),
                CheckIn = r.GetString(4), CheckOut = r.GetString(5), TotalPrice = r.GetDecimal(6),
                Status = r.GetString(7), RoomNumber = r.GetString(8), GuestName = r.GetString(9)
            });
        return list;
    }

    public void AddBooking(Booking b, bool pendingApproval)
    {
        if (DateTime.Parse(b.CheckIn).Date < DateTime.Today)
            throw new InvalidOperationException("Дата заїзду не може бути в минулому.");
        if (DateTime.Parse(b.CheckOut).Date <= DateTime.Parse(b.CheckIn).Date)
            throw new InvalidOperationException("Дата виїзду має бути пізніше дати заїзду.");

        using var c = Open();
        var status = pendingApproval ? "Очікує" : "Заселено";
        var roomStatus = pendingApproval ? "Заброньовано" : "Зайнятий";

        var cmd = c.CreateCommand();
        cmd.CommandText = @"INSERT INTO bookings (room_id, guest_id, check_in, check_out, total_price, status, user_id)
                            VALUES ($r, $g, $ci, $co, $tp, $st, $uid)";
        cmd.Parameters.AddWithValue("$r", b.RoomId);
        cmd.Parameters.AddWithValue("$g", b.GuestId);
        cmd.Parameters.AddWithValue("$ci", b.CheckIn);
        cmd.Parameters.AddWithValue("$co", b.CheckOut);
        cmd.Parameters.AddWithValue("$tp", b.TotalPrice);
        cmd.Parameters.AddWithValue("$st", status);
        cmd.Parameters.AddWithValue("$uid", b.UserId.HasValue ? b.UserId.Value : DBNull.Value);
        cmd.ExecuteNonQuery();

        var cmd2 = c.CreateCommand();
        cmd2.CommandText = "UPDATE rooms SET status=$s WHERE id=$id";
        cmd2.Parameters.AddWithValue("$s", roomStatus);
        cmd2.Parameters.AddWithValue("$id", b.RoomId);
        cmd2.ExecuteNonQuery();
    }

    public void ConfirmCheckIn(int bookingId)
    {
        using var c = Open();
        var get = c.CreateCommand();
        get.CommandText = "SELECT room_id, status FROM bookings WHERE id=$id";
        get.Parameters.AddWithValue("$id", bookingId);
        using var r = get.ExecuteReader();
        if (!r.Read() || r.GetString(1) != "Очікує") return;
        var roomId = r.GetInt32(0);

        var upd = c.CreateCommand();
        upd.CommandText = "UPDATE bookings SET status='Заселено' WHERE id=$id";
        upd.Parameters.AddWithValue("$id", bookingId);
        upd.ExecuteNonQuery();

        var room = c.CreateCommand();
        room.CommandText = "UPDATE rooms SET status='Зайнятий' WHERE id=$id";
        room.Parameters.AddWithValue("$id", roomId);
        room.ExecuteNonQuery();
    }

    public void DeleteBooking(int id, int roomId)
    {
        using var c = Open();
        var cmd = c.CreateCommand();
        cmd.CommandText = "DELETE FROM bookings WHERE id=$id";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();

        RefreshRoomStatus(c, roomId);
    }

    private static void RefreshRoomStatus(SqliteConnection c, int roomId)
    {
        var cmd = c.CreateCommand();
        cmd.CommandText = @"
            SELECT
                COALESCE(SUM(CASE WHEN status='Заселено' THEN 1 ELSE 0 END), 0),
                COALESCE(SUM(CASE WHEN status='Очікує' THEN 1 ELSE 0 END), 0)
            FROM bookings WHERE room_id=$id";
        cmd.Parameters.AddWithValue("$id", roomId);
        using var r = cmd.ExecuteReader();
        r.Read();
        var settled = r.GetInt64(0);
        var pending = r.GetInt64(1);
        var status = settled > 0 ? "Зайнятий" : pending > 0 ? "Заброньовано" : "Вільний";

        var upd = c.CreateCommand();
        upd.CommandText = "UPDATE rooms SET status=$s WHERE id=$id";
        upd.Parameters.AddWithValue("$s", status);
        upd.Parameters.AddWithValue("$id", roomId);
        upd.ExecuteNonQuery();
    }
}
