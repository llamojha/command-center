namespace CommandCenter.Core.Models;

public sealed record AgentLaunchResult(
    AgentProviderDefinition Provider,
    bool Started,
    string StatusMessage,
    string? CommandPreview = null);

