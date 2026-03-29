namespace CommandCenter.Core.Models;

public sealed class TerminalSessionStateChangedEventArgs : EventArgs
{
    public required string State { get; init; }

    public int? ExitCode { get; init; }

    public string? Message { get; init; }
}

