namespace CommandCenter.Core.Models;

public sealed class PersistedLogEntry
{
    public long Id { get; init; }

    public string? SessionId { get; init; }

    public required string Category { get; init; }

    public required string Level { get; init; }

    public required string Message { get; init; }

    public DateTimeOffset CreatedAt { get; init; }
}
