using DBChatApp.Models;

namespace DBChatApp.ViewModels;

public sealed class ViewModelLocator
{
    public MainWindowViewModel Main => new(new User
    {
        Id = Guid.NewGuid().ToString(),
        Name = "Student User",
        Email = "student@chatapp.local",
        Role = "User",
        Status = "Online"
    });
}
