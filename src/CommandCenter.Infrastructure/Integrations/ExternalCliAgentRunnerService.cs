using CommandCenter.Core.Abstractions;
using CommandCenter.Core.Models;

namespace CommandCenter.Infrastructure.Integrations;

public sealed class ExternalCliAgentRunnerService : IAgentRunnerService
{
    private readonly IReadOnlyList<IExternalCliAgentAdapter> _adapters;

    public ExternalCliAgentRunnerService()
        : this(
        [
            new KiroCliAgentAdapter(),
            new CopilotCliAgentAdapter()
        ])
    {
    }

    internal ExternalCliAgentRunnerService(IReadOnlyList<IExternalCliAgentAdapter> adapters)
    {
        _adapters = adapters;
    }

    public async Task<IReadOnlyList<AgentProviderAvailability>> GetProvidersAsync(CancellationToken cancellationToken = default)
    {
        var results = new List<AgentProviderAvailability>(_adapters.Count);

        foreach (var adapter in _adapters)
        {
            var provider = adapter.Provider;
            var (success, message) = await ProcessProbe.CheckExecutableAsync(provider.ExecutableName, adapter.ProbeArguments, cancellationToken);
            var status = success
                ? "Detected locally. Streamed execution is available."
                : $"Not available: {message}";

            results.Add(new AgentProviderAvailability(provider, success, status));
        }

        return results;
    }

    public Task<IAgentRunSession> CreateRunAsync(
        AgentProviderDefinition provider,
        string prompt,
        string? workingDirectory = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var adapter = _adapters.FirstOrDefault(x => x.Provider.Id == provider.Id)
            ?? throw new InvalidOperationException($"No CLI adapter is registered for provider '{provider.Id}'.");

        var invocation = adapter.CreateInvocation(prompt, workingDirectory);
        IAgentRunSession session = new ManagedAgentRunSession(
            adapter.Provider,
            prompt,
            workingDirectory,
            invocation);

        return Task.FromResult(session);
    }
}
