using CommandCenter.Core.Abstractions;
using CommandCenter.Core.Models;

namespace CommandCenter.Infrastructure.Integrations;

public sealed class GitHubProviderService : IGitProviderService
{
    public async Task<IntegrationStatus> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        var (available, message) = await ProcessProbe.CheckExecutableAsync("gh", "--version", cancellationToken);

        return available
            ? new IntegrationStatus(
                "GitHub",
                IsAvailable: true,
                IsConfigured: false,
                StatusMessage: "GitHub CLI detected. App-level auth and provider workflows are not wired yet.")
            : new IntegrationStatus(
                "GitHub",
                IsAvailable: false,
                IsConfigured: false,
                StatusMessage: $"GitHub tooling unavailable: {message}");
    }
}

