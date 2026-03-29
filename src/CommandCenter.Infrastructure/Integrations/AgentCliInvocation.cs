namespace CommandCenter.Infrastructure.Integrations;

internal sealed record AgentCliInvocation(
    string FileName,
    string Arguments,
    string DisplayCommand);
