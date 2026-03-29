using CommandCenter.Core.Models;

namespace CommandCenter.Core.Abstractions;

public interface IOneNoteService
{
    Task<IntegrationStatus> GetStatusAsync(CancellationToken cancellationToken = default);
}

