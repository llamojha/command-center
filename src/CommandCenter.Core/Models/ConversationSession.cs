namespace CommandCenter.Core.Models;

public sealed class ConversationSession
{
    public required string Id { get; init; }

    public required string WorkspaceId { get; init; }

    public required string Title { get; init; }

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset UpdatedAt { get; init; }

    public bool IsTemporary { get; init; }

    public int MessageCount { get; init; }

    public int AgentRunCount { get; init; }

    public int TerminalRunCount { get; init; }

    public int LogCount { get; init; }

    public string? LastMessagePreview { get; init; }

    public string? LastAgentStatus { get; init; }

    public string? LastTerminalStatus { get; init; }

    public string UpdatedLabel => UpdatedAt.ToLocalTime().ToString("g");

    public string MetaLine => $"{MessageCount} msgs | {AgentRunCount} runs | {TerminalRunCount} shells";
}
