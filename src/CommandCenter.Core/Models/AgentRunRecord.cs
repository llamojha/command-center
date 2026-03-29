namespace CommandCenter.Core.Models;

public sealed class AgentRunRecord
{
    public required string Id { get; init; }

    public required string SessionId { get; init; }

    public required string ProviderId { get; init; }

    public required string ProviderName { get; init; }

    public required string Prompt { get; init; }

    public string? WorkingDirectory { get; init; }

    public required string Status { get; init; }

    public DateTimeOffset StartedAt { get; init; }

    public DateTimeOffset? CompletedAt { get; init; }

    public int? ExitCode { get; init; }
}
