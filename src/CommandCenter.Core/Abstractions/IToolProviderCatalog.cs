using CommandCenter.Core.Models;

namespace CommandCenter.Core.Abstractions;

public interface IToolProviderCatalog
{
    Task<IReadOnlyList<ToolProviderDescriptor>> GetToolsAsync(CancellationToken cancellationToken = default);
}
