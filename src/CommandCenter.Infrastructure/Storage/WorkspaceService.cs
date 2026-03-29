using CommandCenter.Core.Abstractions;
using CommandCenter.Core.Models;

namespace CommandCenter.Infrastructure.Storage;

public sealed class WorkspaceService : IWorkspaceService
{
    private readonly AppDataPaths _paths;
    private readonly ISettingsService _settingsService;

    public WorkspaceService(AppDataPaths paths, ISettingsService settingsService)
    {
        _paths = paths;
        _settingsService = settingsService;
    }

    public async Task<IReadOnlyList<WorkspaceDefinition>> GetWorkspacesAsync(CancellationToken cancellationToken = default)
    {
        var settings = await _settingsService.LoadAsync(cancellationToken);
        return settings.Workspaces;
    }

    public async Task<WorkspaceDefinition> EnsureDefaultWorkspaceAsync(CancellationToken cancellationToken = default)
    {
        var settings = await _settingsService.LoadAsync(cancellationToken);

        if (settings.Workspaces.Count > 0)
        {
            return settings.Workspaces.FirstOrDefault(x => x.Id == settings.ActiveWorkspaceId)
                ?? settings.Workspaces[0];
        }

        Directory.CreateDirectory(_paths.SandboxWorkspacePath);

        var workspace = new WorkspaceDefinition
        {
            Id = "sandbox",
            DisplayName = "Sandbox Workspace",
            RootPath = _paths.SandboxWorkspacePath,
            IsTemporary = true
        };

        settings.Workspaces.Add(workspace);
        settings.ActiveWorkspaceId = workspace.Id;
        await _settingsService.SaveAsync(settings, cancellationToken);
        return workspace;
    }

    public async Task<WorkspaceDefinition> AddWorkspaceAsync(string folderPath, CancellationToken cancellationToken = default)
    {
        var fullPath = Path.GetFullPath(folderPath);
        Directory.CreateDirectory(fullPath);

        var settings = await _settingsService.LoadAsync(cancellationToken);
        var existing = settings.Workspaces.FirstOrDefault(x => string.Equals(x.RootPath, fullPath, StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
        {
            settings.ActiveWorkspaceId = existing.Id;
            await _settingsService.SaveAsync(settings, cancellationToken);
            return existing;
        }

        var workspace = new WorkspaceDefinition
        {
            Id = Guid.NewGuid().ToString("N"),
            DisplayName = new DirectoryInfo(fullPath).Name,
            RootPath = fullPath,
            IsTemporary = false
        };

        settings.Workspaces.Add(workspace);
        settings.ActiveWorkspaceId = workspace.Id;
        await _settingsService.SaveAsync(settings, cancellationToken);
        return workspace;
    }
}
