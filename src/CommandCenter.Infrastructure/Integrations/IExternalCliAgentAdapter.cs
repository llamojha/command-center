using CommandCenter.Core.Models;

namespace CommandCenter.Infrastructure.Integrations;

internal interface IExternalCliAgentAdapter
{
    AgentProviderDefinition Provider { get; }

    string ProbeArguments { get; }

    AgentCliInvocation CreateInvocation(string prompt, string? workingDirectory);
}
