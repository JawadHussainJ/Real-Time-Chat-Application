using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;
using DBChatApp.Helpers;
using DBChatApp.Models;
using DBChatApp.Services;

namespace DBChatApp.ViewModels;

public sealed class MainWindowViewModel : BaseViewModel
{
    private readonly ChatService _chatService;
    private readonly AuthService _authService = new();
    private readonly DispatcherTimer _refreshTimer;
    private readonly User _currentUser;

    private ChatSection _activeSection = ChatSection.Chats;
    private string _searchText = string.Empty;
    private string _contactName = string.Empty;
    private string _contactEmail = string.Empty;
    private string _newGroupName = string.Empty;
    private string _messageInput = string.Empty;
    private string _groupMessageInput = string.Empty;
    private string _errorMessage = string.Empty;
    private User? _selectedChat;
    private Group? _selectedGroup;
    private Contact? _selectedContact;
    private Contact? _selectedContactToAdd;

    public MainWindowViewModel(User currentUser)
    {
        _currentUser = currentUser;
        _chatService = new ChatService(currentUser.Id);

        Chats = new ObservableCollection<User>(_chatService.GetChats());
        Contacts = new ObservableCollection<Contact>(_chatService.GetContacts());
        Groups = new ObservableCollection<Group>(_chatService.GetGroups());
        ActiveUsers = new ObservableCollection<User>(_chatService.GetActiveUsers());
        ChatMessages = new ObservableCollection<Message>();
        GroupMessages = new ObservableCollection<Message>();
        GroupMembers = new ObservableCollection<GroupMember>();
        AvailableContactsForGroup = new ObservableCollection<Contact>();

        ChatsView = CollectionViewSource.GetDefaultView(Chats);
        ContactsView = CollectionViewSource.GetDefaultView(Contacts);
        GroupsView = CollectionViewSource.GetDefaultView(Groups);

        ChatsView.Filter = FilterChatItem;
        ContactsView.Filter = FilterContactItem;
        GroupsView.Filter = FilterGroupItem;

        ShowChatsCommand = new RelayCommand(_ => ActiveSection = ChatSection.Chats);
        ShowGroupsCommand = new RelayCommand(_ => ActiveSection = ChatSection.Groups);
        ShowContactsCommand = new RelayCommand(_ =>
        {
            ActiveSection = ChatSection.Contacts;
            ReloadActiveUsers();
        });

        StartChatCommand = new RelayCommand(item => StartChat(item as Contact), item => item is Contact);
        AddActiveUserToContactsCommand = new RelayCommand(item => AddActiveUserToContacts(item as User), item => item is User);
        DeleteChatCommand = new RelayCommand(_ => DeleteSelectedChat(), _ => SelectedChat is not null);
        SaveContactCommand = new RelayCommand(_ => SaveContact());
        DeleteContactCommand = new RelayCommand(item => DeleteContact(item as Contact));
        EditContactCommand = new RelayCommand(item => EditContact(item as Contact));
        ClearContactFormCommand = new RelayCommand(_ => ClearContactForm());
        CreateGroupCommand = new RelayCommand(_ => CreateGroup(), _ => !string.IsNullOrWhiteSpace(NewGroupName));
        DeleteGroupCommand = new RelayCommand(_ => DeleteSelectedGroup(), _ => SelectedGroup is not null);
        AddGroupMemberCommand = new RelayCommand(
            _ => AddGroupMember(),
            _ => SelectedGroup is not null && SelectedContactToAdd is not null && IsCurrentUserGroupOwner);
        RemoveGroupMemberCommand = new RelayCommand(
            item => RemoveGroupMember(item as GroupMember),
            item => item is GroupMember member && SelectedGroup is not null && IsCurrentUserGroupOwner && !member.IsOwner);
        LeaveGroupCommand = new RelayCommand(
            _ => LeaveSelectedGroup(),
            _ => SelectedGroup is not null && !IsCurrentUserGroupOwner);
        SendMessageCommand = new RelayCommand(_ => SendMessage(), _ => !string.IsNullOrWhiteSpace(MessageInput));
        SendGroupMessageCommand = new RelayCommand(_ => SendGroupMessage(), _ => !string.IsNullOrWhiteSpace(GroupMessageInput) && SelectedGroup is not null);
        LogoutCommand = new RelayCommand(_ => Logout());

        _refreshTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        _refreshTimer.Tick += (_, _) => RefreshRealtimeState();
        _refreshTimer.Start();
    }

    public event EventHandler? LogoutRequested;

    public string CurrentUserName => _currentUser.Name;

    public string CurrentUserEmail => _currentUser.Email;

    public string CurrentUserRole => _currentUser.Role;

    public string CurrentUserStatus => _currentUser.Status;

    public ObservableCollection<User> Chats { get; }

    public ObservableCollection<Contact> Contacts { get; }

    public ObservableCollection<Group> Groups { get; }

    public ObservableCollection<User> ActiveUsers { get; }

    public ObservableCollection<Message> ChatMessages { get; }

    public ObservableCollection<Message> GroupMessages { get; }

    public ObservableCollection<GroupMember> GroupMembers { get; }

    public ObservableCollection<Contact> AvailableContactsForGroup { get; }

    public ICollectionView ChatsView { get; }

    public ICollectionView ContactsView { get; }

    public ICollectionView GroupsView { get; }

    public ChatSection ActiveSection
    {
        get => _activeSection;
        set => SetProperty(ref _activeSection, value);
    }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
            {
                ChatsView.Refresh();
                ContactsView.Refresh();
                GroupsView.Refresh();
            }
        }
    }

    public string ContactName
    {
        get => _contactName;
        set
        {
            if (SetProperty(ref _contactName, value))
            {
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    public string ContactEmail
    {
        get => _contactEmail;
        set
        {
            if (SetProperty(ref _contactEmail, value))
            {
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    public string ContactActionLabel => SelectedContact is null ? "+ Add" : "Update";

    public string NewGroupName
    {
        get => _newGroupName;
        set
        {
            if (SetProperty(ref _newGroupName, value))
            {
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    public string MessageInput
    {
        get => _messageInput;
        set
        {
            if (SetProperty(ref _messageInput, value))
            {
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    public string GroupMessageInput
    {
        get => _groupMessageInput;
        set
        {
            if (SetProperty(ref _groupMessageInput, value))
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

    public User? SelectedChat
    {
        get => _selectedChat;
        set
        {
            if (SetProperty(ref _selectedChat, value))
            {
                OnPropertyChanged(nameof(SelectedChatName));
                OnPropertyChanged(nameof(SelectedChatStatus));
                if (value is not null)
                {
                    LoadChatConversation(value);
                }
                else
                {
                    ChatMessages.Clear();
                }
            }
        }
    }

    public Group? SelectedGroup
    {
        get => _selectedGroup;
        set
        {
            if (SetProperty(ref _selectedGroup, value))
            {
                OnPropertyChanged(nameof(SelectedGroupName));
                OnPropertyChanged(nameof(SelectedGroupMemberCount));
                OnPropertyChanged(nameof(IsCurrentUserGroupOwner));
                OnPropertyChanged(nameof(IsGroupSelected));
                OnPropertyChanged(nameof(GroupOwnerControlsVisible));

                if (value is not null)
                {
                    LoadGroupConversation(value);
                    ReloadGroupMembers();
                }
                else
                {
                    GroupMessages.Clear();
                    GroupMembers.Clear();
                    AvailableContactsForGroup.Clear();
                    SelectedContactToAdd = null;
                }
            }

            CommandManager.InvalidateRequerySuggested();
        }
    }

    public Contact? SelectedContactToAdd
    {
        get => _selectedContactToAdd;
        set
        {
            if (SetProperty(ref _selectedContactToAdd, value))
            {
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    public bool IsGroupSelected => SelectedGroup is not null;

    public bool IsCurrentUserGroupOwner =>
        SelectedGroup is not null &&
        string.Equals(SelectedGroup.OwnerUserId, _currentUser.Id, StringComparison.OrdinalIgnoreCase);

    public bool GroupOwnerControlsVisible => IsGroupSelected && IsCurrentUserGroupOwner;

    public Contact? SelectedContact
    {
        get => _selectedContact;
        set
        {
            if (SetProperty(ref _selectedContact, value))
            {
                OnPropertyChanged(nameof(ContactActionLabel));
            }
        }
    }

    public string SelectedChatName => SelectedChat?.Name ?? "No chat selected";

    public string SelectedChatStatus => SelectedChat is null ? "Start a conversation from Contacts" : SelectedChat.Status;

    public bool HasChatMessages => ChatMessages.Count > 0;

    public string SelectedGroupName => SelectedGroup?.Name ?? "Group Name";

    public int SelectedGroupMemberCount => SelectedGroup?.MemberCount ?? 0;

    public RelayCommand ShowChatsCommand { get; }

    public RelayCommand ShowGroupsCommand { get; }

    public RelayCommand ShowContactsCommand { get; }

    public RelayCommand StartChatCommand { get; }

    public RelayCommand AddActiveUserToContactsCommand { get; }

    public RelayCommand DeleteChatCommand { get; }

    public RelayCommand SaveContactCommand { get; }

    public RelayCommand DeleteContactCommand { get; }

    public RelayCommand EditContactCommand { get; }

    public RelayCommand ClearContactFormCommand { get; }

    public RelayCommand CreateGroupCommand { get; }

    public RelayCommand DeleteGroupCommand { get; }

    public RelayCommand AddGroupMemberCommand { get; }

    public RelayCommand RemoveGroupMemberCommand { get; }

    public RelayCommand LeaveGroupCommand { get; }

    public RelayCommand SendMessageCommand { get; }

    public RelayCommand SendGroupMessageCommand { get; }

    public RelayCommand LogoutCommand { get; }

    private bool FilterChatItem(object obj) => string.IsNullOrWhiteSpace(SearchText) ||
        obj is User user && ContainsSearch(user.Name, user.Email, user.LastMessage, user.Status);

    private bool FilterContactItem(object obj) => string.IsNullOrWhiteSpace(SearchText) ||
        obj is Contact contact && ContainsSearch(contact.Name, contact.Email);

    private bool FilterGroupItem(object obj) => string.IsNullOrWhiteSpace(SearchText) ||
        obj is Group group && ContainsSearch(group.Name, group.LastMessage, group.MemberCount.ToString());

    private bool ContainsSearch(params string[] values) => values.Any(value => value.Contains(SearchText, StringComparison.OrdinalIgnoreCase));

    private void StartChat(Contact? contact)
    {
        if (contact is null)
        {
            return;
        }

        ErrorMessage = string.Empty;

        var chat = _chatService.StartChat(contact);
        ReloadChats();
        SelectedChat = Chats.FirstOrDefault(item => item.Id == chat.Id) ?? chat;
        ActiveSection = ChatSection.Chats;
        OnPropertyChanged(nameof(HasChatMessages));
        CommandManager.InvalidateRequerySuggested();
    }

    private void AddActiveUserToContacts(User? user)
    {
        if (user is null)
        {
            return;
        }

        ErrorMessage = string.Empty;

        try
        {
            _chatService.AddContactFromUser(user.Id);
            ReloadContacts();
        }
        catch (InvalidOperationException exception)
        {
            ErrorMessage = exception.Message;
        }
    }

    private void DeleteSelectedChat()
    {
        if (SelectedChat is null)
        {
            return;
        }

        _chatService.DeleteChat(SelectedChat.Id);
        ReloadChats();
        SelectedChat = Chats.FirstOrDefault();
        if (SelectedChat is not null)
        {
            LoadChatConversation(SelectedChat);
        }
        else
        {
            ChatMessages.Clear();
            OnPropertyChanged(nameof(HasChatMessages));
            OnPropertyChanged(nameof(SelectedChatName));
            OnPropertyChanged(nameof(SelectedChatStatus));
        }

        CommandManager.InvalidateRequerySuggested();
    }

    private void LoadChatConversation(User chat)
    {
        OnPropertyChanged(nameof(SelectedChatName));
        OnPropertyChanged(nameof(SelectedChatStatus));
        ChatMessages.Clear();

        foreach (var message in _chatService.GetChatMessages(chat.Id))
        {
            ChatMessages.Add(message);
        }

        OnPropertyChanged(nameof(HasChatMessages));
    }

    private void LoadGroupConversation(Group group)
    {
        OnPropertyChanged(nameof(SelectedGroupName));
        OnPropertyChanged(nameof(SelectedGroupMemberCount));
        GroupMessages.Clear();

        foreach (var message in _chatService.GetGroupMessages(group.Id))
        {
            GroupMessages.Add(message);
        }
    }

    private void ReloadGroupMembers()
    {
        if (SelectedGroup is null)
        {
            if (GroupMembers.Count > 0)
            {
                GroupMembers.Clear();
            }
            if (AvailableContactsForGroup.Count > 0)
            {
                AvailableContactsForGroup.Clear();
            }
            SelectedContactToAdd = null;
            return;
        }

        var fresh = _chatService.GetGroupMembers(SelectedGroup.Id);

        var currentSignature = string.Join("|", GroupMembers.Select(m => m.Id + ":" + m.IsOwner));
        var freshSignature = string.Join("|", fresh.Select(m => m.Id + ":" + m.IsOwner));

        if (currentSignature != freshSignature)
        {
            GroupMembers.Clear();
            foreach (var member in fresh)
            {
                GroupMembers.Add(member);
            }
        }

        OnPropertyChanged(nameof(SelectedGroupMemberCount));
        RefreshAvailableContactsForGroup();
    }

    private void RefreshAvailableContactsForGroup()
    {
        // Remember the user's current pick by Id so we can restore it after the
        // list is rebuilt (the realtime refresh fires every 2s and would
        // otherwise clear the ComboBox selection).
        var previousSelectionId = SelectedContactToAdd?.Id;

        if (SelectedGroup is null)
        {
            if (AvailableContactsForGroup.Count > 0)
            {
                AvailableContactsForGroup.Clear();
            }
            SelectedContactToAdd = null;
            return;
        }

        var existingMemberUserIds = new HashSet<string>(
            GroupMembers.Select(m => m.UserId),
            StringComparer.OrdinalIgnoreCase);

        var desired = Contacts
            .Where(c => !string.IsNullOrWhiteSpace(c.ContactUserId))
            .Where(c => !existingMemberUserIds.Contains(c.ContactUserId))
            .ToList();

        // If the resulting set (compared by Id) is identical to what's already
        // displayed, leave the collection untouched so the ComboBox doesn't
        // reset its dropdown / selection.
        var currentIds = AvailableContactsForGroup.Select(c => c.Id).ToList();
        var desiredIds = desired.Select(c => c.Id).ToList();
        var isSame = currentIds.Count == desiredIds.Count
                     && currentIds.SequenceEqual(desiredIds, StringComparer.OrdinalIgnoreCase);

        if (!isSame)
        {
            AvailableContactsForGroup.Clear();
            foreach (var contact in desired)
            {
                AvailableContactsForGroup.Add(contact);
            }
        }

        // Restore the selection by Id if its instance was replaced by the rebuild.
        if (previousSelectionId is not null)
        {
            var match = AvailableContactsForGroup.FirstOrDefault(c => c.Id == previousSelectionId);
            if (!ReferenceEquals(match, SelectedContactToAdd))
            {
                SelectedContactToAdd = match;
            }
        }
    }

    private void SaveContact()
    {
        if (string.IsNullOrWhiteSpace(ContactEmail) && SelectedContact is null)
        {
            ErrorMessage = "Enter an existing user email to add contact.";
            return;
        }

        ErrorMessage = string.Empty;

        try
        {
            _chatService.SaveContact(new Contact
            {
                Id = SelectedContact?.Id ?? string.Empty,
                Name = ContactName.Trim(),
                Email = ContactEmail.Trim()
            });

            ReloadContacts();
            SelectedContact = null;
            ClearContactForm();
            ContactsView.Refresh();
            OnPropertyChanged(nameof(ContactActionLabel));
        }
        catch (InvalidOperationException exception)
        {
            ErrorMessage = exception.Message;
        }
    }

    private void DeleteContact(Contact? contact)
    {
        if (contact is null)
        {
            return;
        }

        _chatService.DeleteContact(contact.Id);
        ReloadContacts();
        ReloadChats();

        if (SelectedChat is not null && !Chats.Any(chat => chat.Id == SelectedChat.Id))
        {
            SelectedChat = Chats.FirstOrDefault();
        }

        ClearContactForm();
    }

    private void EditContact(Contact? contact)
    {
        if (contact is null)
        {
            return;
        }

        SelectedContact = contact;
        ContactName = contact.Name;
        ContactEmail = contact.Email;
        OnPropertyChanged(nameof(ContactActionLabel));
    }

    private void ClearContactForm()
    {
        ContactName = string.Empty;
        ContactEmail = string.Empty;
        SelectedContact = null;
        OnPropertyChanged(nameof(ContactActionLabel));
    }

    private void CreateGroup()
    {
        if (string.IsNullOrWhiteSpace(NewGroupName))
        {
            return;
        }

        ErrorMessage = string.Empty;

        try
        {
            var saved = _chatService.SaveGroup(new Group
            {
                Name = NewGroupName.Trim(),
                MemberCount = 1,
                LastMessage = "Group created"
            });

            ReloadGroups();
            NewGroupName = string.Empty;
            SelectedGroup = Groups.FirstOrDefault(group => group.Id == saved.Id);
        }
        catch (InvalidOperationException exception)
        {
            ErrorMessage = exception.Message;
        }
    }

    private void DeleteSelectedGroup()
    {
        if (SelectedGroup is null)
        {
            return;
        }

        ErrorMessage = string.Empty;

        try
        {
            _chatService.DeleteGroup(SelectedGroup.Id);
        }
        catch (InvalidOperationException exception)
        {
            ErrorMessage = exception.Message;
            return;
        }

        ReloadGroups();
        SelectedGroup = Groups.FirstOrDefault();
        // Setting SelectedGroup above already loads conversation/members.
        OnPropertyChanged(nameof(SelectedGroupName));
        OnPropertyChanged(nameof(SelectedGroupMemberCount));
        CommandManager.InvalidateRequerySuggested();
    }

    private void LeaveSelectedGroup()
    {
        if (SelectedGroup is null)
        {
            return;
        }

        ErrorMessage = string.Empty;

        try
        {
            _chatService.LeaveGroup(SelectedGroup.Id);
        }
        catch (InvalidOperationException exception)
        {
            ErrorMessage = exception.Message;
            return;
        }

        ReloadGroups();
        SelectedGroup = Groups.FirstOrDefault();
        CommandManager.InvalidateRequerySuggested();
    }

    private void AddGroupMember()
    {
        if (SelectedGroup is null || SelectedContactToAdd is null)
        {
            return;
        }

        ErrorMessage = string.Empty;

        var groupId = SelectedGroup.Id;
        var contact = SelectedContactToAdd;

        try
        {
            _chatService.AddGroupMember(groupId, contact);
        }
        catch (InvalidOperationException exception)
        {
            ErrorMessage = exception.Message;
            return;
        }

        SelectedContactToAdd = null;
        ReloadGroups();
        SelectedGroup = Groups.FirstOrDefault(group => group.Id == groupId) ?? Groups.FirstOrDefault();
    }

    private void RemoveGroupMember(GroupMember? member)
    {
        if (member is null || SelectedGroup is null)
        {
            return;
        }

        ErrorMessage = string.Empty;

        var groupId = SelectedGroup.Id;

        try
        {
            _chatService.RemoveGroupMember(groupId, member.Id);
        }
        catch (InvalidOperationException exception)
        {
            ErrorMessage = exception.Message;
            return;
        }

        ReloadGroups();
        SelectedGroup = Groups.FirstOrDefault(group => group.Id == groupId) ?? Groups.FirstOrDefault();
    }

    private void SendMessage()
    {
        if (SelectedChat is null || string.IsNullOrWhiteSpace(MessageInput))
        {
            return;
        }

        var chatId = SelectedChat.Id;
        _chatService.SendChatMessage(chatId, MessageInput.Trim(), _currentUser.Name);
        MessageInput = string.Empty;
        ReloadChats();
        SelectedChat = Chats.FirstOrDefault(chat => chat.Id == chatId) ?? Chats.FirstOrDefault();
        if (SelectedChat is not null)
        {
            LoadChatConversation(SelectedChat);
        }

        OnPropertyChanged(nameof(HasChatMessages));
    }

    private void SendGroupMessage()
    {
        if (SelectedGroup is null || string.IsNullOrWhiteSpace(GroupMessageInput))
        {
            return;
        }

        ErrorMessage = string.Empty;

        var groupId = SelectedGroup.Id;

        try
        {
            _chatService.SendGroupMessage(groupId, GroupMessageInput.Trim(), _currentUser.Name);
        }
        catch (InvalidOperationException exception)
        {
            ErrorMessage = exception.Message;
            return;
        }

        GroupMessageInput = string.Empty;
        ReloadGroups();
        SelectedGroup = Groups.FirstOrDefault(group => group.Id == groupId) ?? Groups.FirstOrDefault();
        // SelectedGroup setter loads the conversation and members.
    }

    private void ReloadContacts()
    {
        Contacts.Clear();
        foreach (var contact in _chatService.GetContacts())
        {
            Contacts.Add(contact);
        }
        ContactsView.Refresh();
        RefreshAvailableContactsForGroup();
    }

    private void ReloadGroups()
    {
        Groups.Clear();
        foreach (var group in _chatService.GetGroups())
        {
            Groups.Add(group);
        }
        GroupsView.Refresh();
    }

    private void ReloadChats()
    {
        Chats.Clear();
        foreach (var chat in _chatService.GetChats())
        {
            Chats.Add(chat);
        }
        ChatsView.Refresh();
    }

    private void ReloadActiveUsers()
    {
        ActiveUsers.Clear();
        foreach (var user in _chatService.GetActiveUsers())
        {
            ActiveUsers.Add(user);
        }
    }

    private void RefreshRealtimeState()
    {
        var selectedChatId = SelectedChat?.Id;
        var selectedGroupId = SelectedGroup?.Id;

        ReloadActiveUsers();
        ReloadChats();
        ReloadGroups();

        if (!string.IsNullOrWhiteSpace(selectedChatId))
        {
            SelectedChat = Chats.FirstOrDefault(chat => chat.Id == selectedChatId);
        }

        if (SelectedChat is not null)
        {
            LoadChatConversation(SelectedChat);
        }

        if (!string.IsNullOrWhiteSpace(selectedGroupId))
        {
            var refreshedGroup = Groups.FirstOrDefault(group => group.Id == selectedGroupId);
            if (refreshedGroup is null)
            {
                // Current user was removed (or the group was deleted).
                SelectedGroup = Groups.FirstOrDefault();
            }
            else if (!ReferenceEquals(refreshedGroup, _selectedGroup))
            {
                SelectedGroup = refreshedGroup;
            }
            else
            {
                // Same instance — manually pull new messages.
                LoadGroupConversation(refreshedGroup);
                ReloadGroupMembers();
            }
        }
    }

    private void Logout()
    {
        _refreshTimer.Stop();
        _authService.SetPresence(_currentUser.Id, false);
        LogoutRequested?.Invoke(this, EventArgs.Empty);
    }

    public void HandleWindowClosing()
    {
        _refreshTimer.Stop();
        _authService.SetPresence(_currentUser.Id, false);
    }
}
