using CommandCenter.Core.Abstractions;
using CommandCenter.Core.Enums;
using CommandCenter.Core.Models;
using Microsoft.Data.Sqlite;

namespace CommandCenter.Infrastructure.Storage;

public sealed class SqliteRuntimeHistoryService : IRuntimeHistoryService
{
    private readonly IStorageService _storageService;

    public SqliteRuntimeHistoryService(IStorageService storageService)
    {
        _storageService = storageService;
    }

    public async Task RecordLogAsync(
        string? sessionId,
        string category,
        string level,
        string message,
        CancellationToken cancellationToken = default)
    {
        await _storageService.InitializeAsync(cancellationToken);

        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);

        var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO logs (session_id, category, level, message, created_utc)
            VALUES ($sessionId, $category, $level, $message, $createdUtc);
            """;
        command.Parameters.AddWithValue("$sessionId", (object?)sessionId ?? DBNull.Value);
        command.Parameters.AddWithValue("$category", category);
        command.Parameters.AddWithValue("$level", level);
        command.Parameters.AddWithValue("$message", message);
        command.Parameters.AddWithValue("$createdUtc", DateTimeOffset.UtcNow.ToString("O"));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<AgentRunRecord> StartAgentRunAsync(
        string sessionId,
        AgentProviderDefinition provider,
        string prompt,
        string? workingDirectory,
        CancellationToken cancellationToken = default)
    {
        await _storageService.InitializeAsync(cancellationToken);

        var record = new AgentRunRecord
        {
            Id = Guid.NewGuid().ToString("N"),
            SessionId = sessionId,
            ProviderId = provider.Id,
            ProviderName = provider.DisplayName,
            Prompt = prompt,
            WorkingDirectory = workingDirectory,
            Status = "Running",
            StartedAt = DateTimeOffset.UtcNow
        };

        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);

        var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO agent_runs (id, session_id, provider_id, provider_name, prompt, working_directory, status, created_utc, completed_utc, exit_code)
            VALUES ($id, $sessionId, $providerId, $providerName, $prompt, $workingDirectory, $status, $createdUtc, NULL, NULL);
            """;
        command.Parameters.AddWithValue("$id", record.Id);
        command.Parameters.AddWithValue("$sessionId", record.SessionId);
        command.Parameters.AddWithValue("$providerId", record.ProviderId);
        command.Parameters.AddWithValue("$providerName", record.ProviderName);
        command.Parameters.AddWithValue("$prompt", record.Prompt);
        command.Parameters.AddWithValue("$workingDirectory", (object?)record.WorkingDirectory ?? DBNull.Value);
        command.Parameters.AddWithValue("$status", record.Status);
        command.Parameters.AddWithValue("$createdUtc", record.StartedAt.ToString("O"));
        await command.ExecuteNonQueryAsync(cancellationToken);

        return record;
    }

    public async Task AppendAgentRunOutputAsync(
        string runId,
        AgentRunOutputKind kind,
        string text,
        CancellationToken cancellationToken = default)
    {
        await _storageService.InitializeAsync(cancellationToken);

        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);

        var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO agent_run_events (run_id, kind, text, created_utc)
            VALUES ($runId, $kind, $text, $createdUtc);
            """;
        command.Parameters.AddWithValue("$runId", runId);
        command.Parameters.AddWithValue("$kind", kind.ToString());
        command.Parameters.AddWithValue("$text", text);
        command.Parameters.AddWithValue("$createdUtc", DateTimeOffset.UtcNow.ToString("O"));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task CompleteAgentRunAsync(
        string runId,
        string status,
        int? exitCode,
        CancellationToken cancellationToken = default)
    {
        await _storageService.InitializeAsync(cancellationToken);

        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);

        var command = connection.CreateCommand();
        command.CommandText =
            """
            UPDATE agent_runs
            SET status = $status,
                completed_utc = $completedUtc,
                exit_code = $exitCode
            WHERE id = $runId;
            """;
        command.Parameters.AddWithValue("$status", status);
        command.Parameters.AddWithValue("$completedUtc", DateTimeOffset.UtcNow.ToString("O"));
        command.Parameters.AddWithValue("$exitCode", (object?)exitCode ?? DBNull.Value);
        command.Parameters.AddWithValue("$runId", runId);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<TerminalRunRecord> StartTerminalRunAsync(
        string sessionId,
        string terminalSessionId,
        TerminalProfile profile,
        string? workingDirectory,
        CancellationToken cancellationToken = default)
    {
        await _storageService.InitializeAsync(cancellationToken);

        var record = new TerminalRunRecord
        {
            Id = Guid.NewGuid().ToString("N"),
            SessionId = sessionId,
            TerminalSessionId = terminalSessionId,
            ProfileId = profile.Id,
            ProfileName = profile.DisplayName,
            WorkingDirectory = workingDirectory,
            Status = "Running",
            StartedAt = DateTimeOffset.UtcNow
        };

        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);

        var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO terminal_runs (id, session_id, terminal_session_id, profile_id, profile_name, working_directory, status, created_utc, completed_utc, exit_code)
            VALUES ($id, $sessionId, $terminalSessionId, $profileId, $profileName, $workingDirectory, $status, $createdUtc, NULL, NULL);
            """;
        command.Parameters.AddWithValue("$id", record.Id);
        command.Parameters.AddWithValue("$sessionId", record.SessionId);
        command.Parameters.AddWithValue("$terminalSessionId", record.TerminalSessionId);
        command.Parameters.AddWithValue("$profileId", record.ProfileId);
        command.Parameters.AddWithValue("$profileName", record.ProfileName);
        command.Parameters.AddWithValue("$workingDirectory", (object?)record.WorkingDirectory ?? DBNull.Value);
        command.Parameters.AddWithValue("$status", record.Status);
        command.Parameters.AddWithValue("$createdUtc", record.StartedAt.ToString("O"));
        await command.ExecuteNonQueryAsync(cancellationToken);

        return record;
    }

    public async Task AppendTerminalOutputAsync(
        string runId,
        string text,
        bool isError,
        CancellationToken cancellationToken = default)
    {
        await _storageService.InitializeAsync(cancellationToken);

        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);

        var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO terminal_output_entries (run_id, text, is_error, created_utc)
            VALUES ($runId, $text, $isError, $createdUtc);
            """;
        command.Parameters.AddWithValue("$runId", runId);
        command.Parameters.AddWithValue("$text", text);
        command.Parameters.AddWithValue("$isError", isError ? 1 : 0);
        command.Parameters.AddWithValue("$createdUtc", DateTimeOffset.UtcNow.ToString("O"));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task CompleteTerminalRunAsync(
        string runId,
        string status,
        int? exitCode,
        CancellationToken cancellationToken = default)
    {
        await _storageService.InitializeAsync(cancellationToken);

        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);

        var command = connection.CreateCommand();
        command.CommandText =
            """
            UPDATE terminal_runs
            SET status = $status,
                completed_utc = $completedUtc,
                exit_code = $exitCode
            WHERE id = $runId;
            """;
        command.Parameters.AddWithValue("$status", status);
        command.Parameters.AddWithValue("$completedUtc", DateTimeOffset.UtcNow.ToString("O"));
        command.Parameters.AddWithValue("$exitCode", (object?)exitCode ?? DBNull.Value);
        command.Parameters.AddWithValue("$runId", runId);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<SessionActivitySummary> GetSessionActivitySummaryAsync(
        string sessionId,
        CancellationToken cancellationToken = default)
    {
        await _storageService.InitializeAsync(cancellationToken);

        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);

        var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT
                (SELECT COUNT(*) FROM conversation_messages WHERE session_id = $sessionId),
                (SELECT COUNT(*) FROM agent_runs WHERE session_id = $sessionId),
                (SELECT COUNT(*) FROM terminal_runs WHERE session_id = $sessionId),
                (SELECT COUNT(*) FROM logs WHERE session_id = $sessionId),
                (SELECT status FROM agent_runs WHERE session_id = $sessionId ORDER BY created_utc DESC LIMIT 1),
                (SELECT status FROM terminal_runs WHERE session_id = $sessionId ORDER BY created_utc DESC LIMIT 1),
                (SELECT body FROM conversation_messages WHERE session_id = $sessionId ORDER BY created_utc DESC, id DESC LIMIT 1);
            """;
        command.Parameters.AddWithValue("$sessionId", sessionId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);

        return new SessionActivitySummary
        {
            SessionId = sessionId,
            MessageCount = reader.GetInt32(0),
            AgentRunCount = reader.GetInt32(1),
            TerminalRunCount = reader.GetInt32(2),
            LogCount = reader.GetInt32(3),
            LastAgentStatus = reader.IsDBNull(4) ? null : reader.GetString(4),
            LastTerminalStatus = reader.IsDBNull(5) ? null : reader.GetString(5),
            LastMessagePreview = reader.IsDBNull(6) ? null : reader.GetString(6)
        };
    }

    private SqliteConnection CreateConnection()
    {
        return new SqliteConnection($"Data Source={_storageService.DatabasePath}");
    }
}
