using System.ComponentModel;
using System.Windows;
using DBChatApp.Models;
using DBChatApp.ViewModels;

namespace DBChatApp.Views;

public partial class AdminWindow : Window
{
    public AdminWindow(User currentUser)
    {
        InitializeComponent();
        var viewModel = new AdminWindowViewModel(currentUser);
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
        if (DataContext is AdminWindowViewModel viewModel)
        {
            viewModel.HandleWindowClosing();
        }

        base.OnClosing(e);
    }
}
