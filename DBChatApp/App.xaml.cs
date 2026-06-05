using System.Configuration;
using System.Data;
using System.Windows;
using DBChatApp.Services;
using DBChatApp.Views;

namespace DBChatApp
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            try
            {
                new DatabaseInitializer().EnsureCreated();
                var loginWindow = new LoginWindow();
                loginWindow.Show();
            }
            catch (Exception exception)
            {
                MessageBox.Show(exception.Message, "ChatApp startup error", MessageBoxButton.OK, MessageBoxImage.Error);
                Shutdown();
            }
        }
    }

}
