using CommandCenter.Core.Enums;
using CommandCenter.Core.Models;

namespace CommandCenter.Core.Abstractions;

public interface ITerminalSession : IAsyncDisposable
{
    string Id { get; }

    TerminalProfile Profile { get; }

    TerminalHostingMode HostingMode { get; }

    event EventHandler<TerminalOutputReceivedEventArgs>? OutputReceived;

    event EventHandler<TerminalSessionStateChangedEventArgs>? StateChanged;

    Task StartAsync(CancellationToken cancellationToken = default);

    Task WriteInputAsync(string input, CancellationToken cancellationToken = default);

    Task StopAsync(CancellationToken cancellationToken = default);
}

