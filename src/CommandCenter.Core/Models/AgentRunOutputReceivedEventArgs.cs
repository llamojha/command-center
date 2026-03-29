using CommandCenter.Core.Enums;

namespace CommandCenter.Core.Models;

public sealed class AgentRunOutputReceivedEventArgs : EventArgs
{
    public required string Text { get; init; }

    public required AgentRunOutputKind Kind { get; init; }
}
