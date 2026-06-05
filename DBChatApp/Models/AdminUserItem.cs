namespace DBChatApp.Models;

public sealed class AdminUserItem
{
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Role { get; set; } = "User";

    public bool IsBlocked { get; set; }

    public string StatusLabel => IsBlocked ? "Blocked" : "Active";
}
