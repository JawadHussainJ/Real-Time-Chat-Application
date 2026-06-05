namespace DBChatApp.Models;

public sealed class User
{
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Role { get; set; } = "User";

    public string Status { get; set; } = "Online";

    public string LastMessage { get; set; } = string.Empty;
}
