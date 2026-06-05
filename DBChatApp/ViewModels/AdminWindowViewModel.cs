using System.Collections.ObjectModel;
using System.Windows.Input;
using DBChatApp.Helpers;
using DBChatApp.Models;
using DBChatApp.Services;

namespace DBChatApp.ViewModels;

public sealed class AdminWindowViewModel : BaseViewModel
{
    private readonly AdminService _adminService = new();
    private readonly AuthService _authService = new();
    private readonly User _currentUser;

    private string _searchText = string.Empty;
    private string _nameInput = string.Empty;
    private string _emailInput = string.Empty;
    private string _passwordInput = string.Empty;
    private string _roleInput = "User";
    private string _errorMessage = string.Empty;
    private AdminUserItem? _selectedUser;
    private int _totalUsers;
    private int _activeUsers;
    private int _blockedUsers;

    public AdminWindowViewModel(User currentUser)
    {
        _currentUser = currentUser;
        Users = new ObservableCollection<AdminUserItem>();
        Roles = new ObservableCollection<string> { "User", "Admin" };

        SaveUserCommand = new RelayCommand(_ => SaveUser(), _ => CanSaveUser());
        EditUserCommand = new RelayCommand(item => EditUser(item as AdminUserItem));
        DeleteUserCommand = new RelayCommand(item => DeleteUser(item as AdminUserItem), item => item is AdminUserItem user && user.Id != _currentUser.Id);
        ToggleBlockUserCommand = new RelayCommand(item => ToggleBlockUser(item as AdminUserItem), item => item is AdminUserItem user && user.Id != _currentUser.Id);
        ClearFormCommand = new RelayCommand(_ => ClearForm());
        LogoutCommand = new RelayCommand(_ => Logout());

        LoadData();
    }

    public event EventHandler? LogoutRequested;

    public ObservableCollection<AdminUserItem> Users { get; }

    public ObservableCollection<string> Roles { get; }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
            {
                LoadUsers();
            }
        }
    }

    public string NameInput
    {
        get => _nameInput;
        set
        {
            if (SetProperty(ref _nameInput, value))
            {
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    public string EmailInput
    {
        get => _emailInput;
        set
        {
            if (SetProperty(ref _emailInput, value))
            {
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    public string PasswordInput
    {
        get => _passwordInput;
        set
        {
            if (SetProperty(ref _passwordInput, value))
            {
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    public string RoleInput
    {
        get => _roleInput;
        set
        {
            if (SetProperty(ref _roleInput, value))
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

    public AdminUserItem? SelectedUser
    {
        get => _selectedUser;
        set
        {
            if (SetProperty(ref _selectedUser, value))
            {
                OnPropertyChanged(nameof(ActionLabel));
            }
        }
    }

    public string ActionLabel => SelectedUser is null ? "+ Add User" : "Update User";

    public int TotalUsers
    {
        get => _totalUsers;
        set => SetProperty(ref _totalUsers, value);
    }

    public int ActiveUsers
    {
        get => _activeUsers;
        set => SetProperty(ref _activeUsers, value);
    }

    public int BlockedUsers
    {
        get => _blockedUsers;
        set => SetProperty(ref _blockedUsers, value);
    }

    public RelayCommand SaveUserCommand { get; }

    public RelayCommand EditUserCommand { get; }

    public RelayCommand DeleteUserCommand { get; }

    public RelayCommand ToggleBlockUserCommand { get; }

    public RelayCommand ClearFormCommand { get; }

    public RelayCommand LogoutCommand { get; }

    private bool CanSaveUser() =>
        !string.IsNullOrWhiteSpace(NameInput) &&
        !string.IsNullOrWhiteSpace(EmailInput) &&
        !string.IsNullOrWhiteSpace(RoleInput) &&
        (SelectedUser is not null || !string.IsNullOrWhiteSpace(PasswordInput));

    private void LoadData()
    {
        LoadUsers();
        LoadStats();
    }

    private void LoadUsers()
    {
        Users.Clear();
        foreach (var user in _adminService.GetUsers(SearchText))
        {
            Users.Add(user);
        }
    }

    private void LoadStats()
    {
        var stats = _adminService.GetDashboardCounts();
        TotalUsers = stats.Total;
        ActiveUsers = stats.Active;
        BlockedUsers = stats.Blocked;
    }

    private void SaveUser()
    {
        if (!CanSaveUser())
        {
            return;
        }

        ErrorMessage = string.Empty;

        try
        {
            if (SelectedUser is null)
            {
                _adminService.CreateUser(NameInput.Trim(), EmailInput.Trim(), RoleInput.Trim(), PasswordInput.Trim());
            }
            else
            {
                var password = string.IsNullOrWhiteSpace(PasswordInput) ? null : PasswordInput.Trim();
                _adminService.UpdateUser(SelectedUser.Id, NameInput.Trim(), EmailInput.Trim(), RoleInput.Trim(), password);
            }

            ClearForm();
            LoadData();
        }
        catch
        {
            ErrorMessage = "User action failed. Check email uniqueness and database connection.";
        }
    }

    private void EditUser(AdminUserItem? user)
    {
        if (user is null)
        {
            return;
        }

        SelectedUser = user;
        NameInput = user.Name;
        EmailInput = user.Email;
        PasswordInput = string.Empty;
        RoleInput = user.Role;
        OnPropertyChanged(nameof(ActionLabel));
    }

    private void DeleteUser(AdminUserItem? user)
    {
        if (user is null || user.Id == _currentUser.Id)
        {
            return;
        }

        ErrorMessage = string.Empty;

        try
        {
            _adminService.DeleteUser(user.Id);
            LoadData();
        }
        catch
        {
            ErrorMessage = "Could not delete user.";
        }
    }

    private void ToggleBlockUser(AdminUserItem? user)
    {
        if (user is null || user.Id == _currentUser.Id)
        {
            return;
        }

        ErrorMessage = string.Empty;

        try
        {
            _adminService.SetBlocked(user.Id, !user.IsBlocked);
            LoadData();
        }
        catch
        {
            ErrorMessage = "Could not update block status.";
        }
    }

    private void ClearForm()
    {
        NameInput = string.Empty;
        EmailInput = string.Empty;
        PasswordInput = string.Empty;
        RoleInput = "User";
        SelectedUser = null;
        OnPropertyChanged(nameof(ActionLabel));
    }

    private void Logout()
    {
        _authService.SetPresence(_currentUser.Id, false);
        LogoutRequested?.Invoke(this, EventArgs.Empty);
    }

    public void HandleWindowClosing()
    {
        _authService.SetPresence(_currentUser.Id, false);
    }
}
