using CommandCenter.Core.Models;

namespace CommandCenter.Core.Abstractions;

public interface IWorkspaceService
{
    Task<IReadOnlyList<WorkspaceDefinition>> GetWorkspacesAsync(CancellationToken cancellationToken = default);

    Task<WorkspaceDefinition> EnsureDefaultWorkspaceAsync(CancellationToken cancellationToken = default);

    Task<WorkspaceDefinition> AddWorkspaceAsync(string folderPath, CancellationToken cancellationToken = default);
}
