using System.Windows;
using DBChatApp.Models;
using DBChatApp.ViewModels;

namespace DBChatApp.Views;

public partial class LoginWindow : Window
{
    public LoginWindow()
    {
        InitializeComponent();
        var viewModel = new LoginViewModel();
        viewModel.LoginSucceeded += OnLoginSucceeded;
        DataContext = viewModel;
    }

    private void OnLoginSucceeded(object? sender, User user)
    {
        if (string.Equals(user.Role, "Admin", StringComparison.OrdinalIgnoreCase))
        {
            new AdminWindow(user).Show();
        }
        else
        {
            new MainWindow(user).Show();
        }

        Close();
    }
}
