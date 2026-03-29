using CommandCenter.Core.Models;

namespace CommandCenter.Core.Abstractions;

public interface IAgentRunSession : IAsyncDisposable
{
    string Id { get; }

    AgentProviderDefinition Provider { get; }

    string Prompt { get; }

    string? WorkingDirectory { get; }

    Task Completion { get; }

    event EventHandler<AgentRunOutputReceivedEventArgs>? OutputReceived;

    event EventHandler<AgentRunStateChangedEventArgs>? StateChanged;

    Task StartAsync(CancellationToken cancellationToken = default);

    Task CancelAsync(CancellationToken cancellationToken = default);
}
