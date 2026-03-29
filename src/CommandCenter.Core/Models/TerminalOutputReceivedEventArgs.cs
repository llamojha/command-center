namespace CommandCenter.Core.Models;

public sealed class TerminalOutputReceivedEventArgs : EventArgs
{
    public required string Text { get; init; }

    public bool IsError { get; init; }
}

