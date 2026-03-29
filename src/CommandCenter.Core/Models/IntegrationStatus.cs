namespace CommandCenter.Core.Models;

public sealed record IntegrationStatus(
    string Name,
    bool IsAvailable,
    bool IsConfigured,
    string StatusMessage);

