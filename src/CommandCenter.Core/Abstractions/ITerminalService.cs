using CommandCenter.Core.Models;

namespace CommandCenter.Core.Abstractions;

public interface ITerminalService
{
    Task<IReadOnlyList<TerminalProfile>> GetProfilesAsync(CancellationToken cancellationToken = default);

    Task<ITerminalSession> CreateSessionAsync(
        TerminalProfile profile,
        string? workingDirectory = null,
        CancellationToken cancellationToken = default);
}
