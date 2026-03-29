using CommandCenter.Core.Abstractions;
using CommandCenter.Core.Models;

namespace CommandCenter.Infrastructure.Integrations;

public sealed class OneNoteGraphService : IOneNoteService
{
    public Task<IntegrationStatus> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        var status = new IntegrationStatus(
            "OneNote",
            IsAvailable: false,
            IsConfigured: false,
            StatusMessage: "Delegated Microsoft Graph auth and OneNote calls are scaffolded as interfaces only in this MVP.");

        return Task.FromResult(status);
    }
}

