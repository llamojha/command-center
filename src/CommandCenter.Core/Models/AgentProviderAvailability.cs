namespace CommandCenter.Core.Models;

public sealed record AgentProviderAvailability(
    AgentProviderDefinition Provider,
    bool IsAvailable,
    string StatusMessage);

