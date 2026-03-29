using CommandCenter.Core.Models;

namespace CommandCenter.Core.Abstractions;

public interface ISpeechService
{
    Task<SpeechCapabilities> GetCapabilitiesAsync(CancellationToken cancellationToken = default);

    Task SpeakAsync(string text, CancellationToken cancellationToken = default);

    Task StartPushToTalkAsync(CancellationToken cancellationToken = default);

    Task<string?> StopPushToTalkAsync(CancellationToken cancellationToken = default);
}
