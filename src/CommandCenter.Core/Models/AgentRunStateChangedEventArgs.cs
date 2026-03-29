namespace CommandCenter.Core.Models;

public sealed class AgentRunStateChangedEventArgs : EventArgs
{
    public required string State { get; init; }

    public int? ExitCode { get; init; }

    public string? Message { get; init; }
}
