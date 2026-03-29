using CommandCenter.Core.Models;

namespace CommandCenter.Infrastructure.Integrations;

internal sealed class CopilotCliAgentAdapter : IExternalCliAgentAdapter
{
    public AgentProviderDefinition Provider { get; } = new(
        "copilot-cli",
        "Copilot CLI",
        "GitHub Copilot CLI runner with streamed output and cancellation.",
        "gh",
        "Expected GitHub CLI extension: gh copilot");

    public string ProbeArguments => "copilot --help";

    public AgentCliInvocation CreateInvocation(string prompt, string? workingDirectory)
    {
        _ = workingDirectory;
        var escapedPrompt = CommandLineEscaper.Quote(prompt);
        return new AgentCliInvocation(
            Provider.ExecutableName,
            $"copilot suggest {escapedPrompt}",
            $"gh copilot suggest {escapedPrompt}");
    }
}
