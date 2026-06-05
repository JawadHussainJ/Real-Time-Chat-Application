namespace DBChatApp.Models;

public sealed class Contact
{
    public string Id { get; set; } = string.Empty;

    public string ContactUserId { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;
}
