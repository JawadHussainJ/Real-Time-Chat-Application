using System.ComponentModel;
using System.Windows;
using DBChatApp.Models;
using DBChatApp.ViewModels;
using DBChatApp.Views;

namespace DBChatApp
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
            : this(new User
            {
                Id = Guid.NewGuid().ToString(),
                Name = "Student User",
                Email = "student@chatapp.local",
                Role = "User",
                Status = "Online"
            })
        {
        }

        public MainWindow(User currentUser)
        {
            InitializeComponent();
            var viewModel = new MainWindowViewModel(currentUser);
            viewModel.LogoutRequested += OnLogoutRequested;
            DataContext = viewModel;
        }

        private void OnLogoutRequested(object? sender, EventArgs e)
        {
            var loginWindow = new LoginWindow();
            loginWindow.Show();
            Close();
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            if (DataContext is MainWindowViewModel viewModel)
            {
                viewModel.HandleWindowClosing();
            }

            base.OnClosing(e);
        }
    }
}