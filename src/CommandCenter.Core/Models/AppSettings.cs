namespace CommandCenter.Core.Models;

public sealed class AppSettings
{
    public string? PreferredAgentId { get; set; }

    public string? PreferredTerminalProfileId { get; set; }

    public bool AutoSpeakResponses { get; set; }

    public string? ActiveWorkspaceId { get; set; }

    public Dictionary<string, string> ActiveSessionIdsByWorkspace { get; set; } = [];

    public List<WorkspaceDefinition> Workspaces { get; set; } = [];
}
