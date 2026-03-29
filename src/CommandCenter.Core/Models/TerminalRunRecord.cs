namespace CommandCenter.Core.Models;

public sealed class TerminalRunRecord
{
    public required string Id { get; init; }

    public required string SessionId { get; init; }

    public required string TerminalSessionId { get; init; }

    public required string ProfileId { get; init; }

    public required string ProfileName { get; init; }

    public string? WorkingDirectory { get; init; }

    public required string Status { get; init; }

    public DateTimeOffset StartedAt { get; init; }

    public DateTimeOffset? CompletedAt { get; init; }

    public int? ExitCode { get; init; }
}
