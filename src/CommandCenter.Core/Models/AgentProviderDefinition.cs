namespace CommandCenter.Core.Models;

public sealed record AgentProviderDefinition(
    string Id,
    string DisplayName,
    string Description,
    string ExecutableName,
    string StartupHint);

