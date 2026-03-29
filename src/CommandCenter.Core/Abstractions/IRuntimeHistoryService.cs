using CommandCenter.Core.Enums;
using CommandCenter.Core.Models;

namespace CommandCenter.Core.Abstractions;

public interface IRuntimeHistoryService
{
    Task RecordLogAsync(
        string? sessionId,
        string category,
        string level,
        string message,
        CancellationToken cancellationToken = default);

    Task<AgentRunRecord> StartAgentRunAsync(
        string sessionId,
        AgentProviderDefinition provider,
        string prompt,
        string? workingDirectory,
        CancellationToken cancellationToken = default);

    Task AppendAgentRunOutputAsync(
        string runId,
        AgentRunOutputKind kind,
        string text,
        CancellationToken cancellationToken = default);

    Task CompleteAgentRunAsync(
        string runId,
        string status,
        int? exitCode,
        CancellationToken cancellationToken = default);

    Task<TerminalRunRecord> StartTerminalRunAsync(
        string sessionId,
        string terminalSessionId,
        TerminalProfile profile,
        string? workingDirectory,
        CancellationToken cancellationToken = default);

    Task AppendTerminalOutputAsync(
        string runId,
        string text,
        bool isError,
        CancellationToken cancellationToken = default);

    Task CompleteTerminalRunAsync(
        string runId,
        string status,
        int? exitCode,
        CancellationToken cancellationToken = default);

    Task<SessionActivitySummary> GetSessionActivitySummaryAsync(
        string sessionId,
        CancellationToken cancellationToken = default);
}
