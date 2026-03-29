namespace CommandCenter.Core.Models;

public sealed record ToolProviderDescriptor(
    string Id,
    string DisplayName,
    string Description,
    bool IsAvailable,
    string StatusMessage);
