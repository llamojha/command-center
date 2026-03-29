using CommandCenter.Core.Models;

namespace CommandCenter.Core.Abstractions;

public interface IGitProviderService
{
    Task<IntegrationStatus> GetStatusAsync(CancellationToken cancellationToken = default);
}

