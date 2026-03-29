namespace CommandCenter.Core.Models;

public sealed class WorkspaceDefinition
{
    public required string Id { get; init; }

    public required string DisplayName { get; init; }

    public required string RootPath { get; init; }

    public bool IsTemporary { get; init; }
}
