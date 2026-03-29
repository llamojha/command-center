using CommandCenter.Core.Models;

namespace CommandCenter.Core.Abstractions;

public interface IAgentRunnerService
{
    Task<IReadOnlyList<AgentProviderAvailability>> GetProvidersAsync(CancellationToken cancellationToken = default);

    Task<IAgentRunSession> CreateRunAsync(
        AgentProviderDefinition provider,
        string prompt,
        string? workingDirectory = null,
        CancellationToken cancellationToken = default);
}
