using System.Windows.Input;
using DBChatApp.Helpers;
using DBChatApp.Models;
using DBChatApp.Services;

namespace DBChatApp.ViewModels;

public sealed class LoginViewModel : BaseViewModel
{
    private readonly AuthService _authService = new();

    private string _email = "student@chatapp.local";
    private string _password = "1234";
    private string _errorMessage = string.Empty;

    public LoginViewModel()
    {
        LoginCommand = new RelayCommand(_ => Login(), _ => CanLogin());
    }

    public event EventHandler<User>? LoginSucceeded;

    public string Email
    {
        get => _email;
        set
        {
            if (SetProperty(ref _email, value))
            {
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    public string Password
    {
        get => _password;
        set
        {
            if (SetProperty(ref _password, value))
            {
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    public string ErrorMessage
    {
        get => _errorMessage;
        set => SetProperty(ref _errorMessage, value);
    }

    public ICommand LoginCommand { get; }

    private bool CanLogin() => !string.IsNullOrWhiteSpace(Email) && !string.IsNullOrWhiteSpace(Password);

    private void Login()
    {
        ErrorMessage = string.Empty;

        try
        {
            var user = _authService.Login(Email.Trim(), Password);
            if (user is null)
            {
                ErrorMessage = "Invalid email or password.";
                return;
            }

            _authService.SetPresence(user.Id, true);
            LoginSucceeded?.Invoke(this, user);
        }
        catch (InvalidOperationException exception)
        {
            ErrorMessage = exception.Message;
        }
        catch
        {
            ErrorMessage = "Unable to login. Please check database connection.";
        }
    }
}
