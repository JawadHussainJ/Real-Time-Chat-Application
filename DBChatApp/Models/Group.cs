namespace DBChatApp.Models;

public sealed class Group
{
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public int MemberCount { get; set; }

    public string LastMessage { get; set; } = string.Empty;

    public string OwnerUserId { get; set; } = string.Empty;
}
