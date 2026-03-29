using CommandCenter.Core.Models;

namespace CommandCenter.Infrastructure.Integrations;

internal sealed class KiroCliAgentAdapter : IExternalCliAgentAdapter
{
    public AgentProviderDefinition Provider { get; } = new(
        "kiro-cli",
        "KiroCLI",
        "Kiro CLI runner with streamed output and cancellation.",
        "kiro",
        "Expected CLI entrypoint: kiro");

    public string ProbeArguments => "--help";

    public AgentCliInvocation CreateInvocation(string prompt, string? workingDirectory)
    {
        _ = workingDirectory;
        var escapedPrompt = CommandLineEscaper.Quote(prompt);
        return new AgentCliInvocation(
            Provider.ExecutableName,
            escapedPrompt,
            $"kiro {escapedPrompt}");
    }
}
