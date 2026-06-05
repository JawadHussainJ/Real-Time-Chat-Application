namespace DBChatApp.Models;

public sealed class Message
{
    public string Id { get; set; } = string.Empty;

    public string SenderName { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public DateTime SentAt { get; set; } = DateTime.Now;

    public bool IsOutgoing { get; set; }
}
