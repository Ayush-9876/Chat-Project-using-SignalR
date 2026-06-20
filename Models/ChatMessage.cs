public class ChatMessage
{
    public int Id { get; set; }

    public string SenderId { get; set; }

    public string? ReceiverId { get; set; }   // null for group

    public int? GroupId { get; set; }         // for group chat

    public string Message { get; set; }

    public DateTime SentAt { get; set; } = DateTime.Now;

    public bool IsRead { get; set; }

    public MessageType Type { get; set; }
}

public enum MessageType
{
    Private = 1,
    Group = 2
}