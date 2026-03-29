namespace CommandCenter.Core.Models;

public sealed class ConversationMessage
{
    public required string Author { get; init; }

    public required string Body { get; init; }

    public bool IsFromAssistant { get; init; }

    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.Now;

    public string TimeLabel => Timestamp.ToLocalTime().ToString("HH:mm");
}

