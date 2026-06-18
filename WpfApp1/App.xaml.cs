using System.Windows;
using WpfApp1.Views;

namespace WpfApp1;

public partial class App : Application
{
    private void OnStartup(object sender, StartupEventArgs e)
    {
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        var loginWnd = new LoginWindow();
        if (loginWnd.ShowDialog() != true || loginWnd.Account == null)
        {
            Shutdown();
            return;
        }
        ShutdownMode = ShutdownMode.OnLastWindowClose;
        new MainWindow(loginWnd.Account).Show();
    }
}
