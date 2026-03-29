namespace CommandCenter.Core.Models;

public sealed class SessionActivitySummary
{
    public required string SessionId { get; init; }

    public int MessageCount { get; init; }

    public int AgentRunCount { get; init; }

    public int TerminalRunCount { get; init; }

    public int LogCount { get; init; }

    public string? LastAgentStatus { get; init; }

    public string? LastTerminalStatus { get; init; }

    public string? LastMessagePreview { get; init; }

    public string SummaryLine =>
        $"{MessageCount} messages | {AgentRunCount} agent runs | {TerminalRunCount} terminal runs | {LogCount} logs";
}
