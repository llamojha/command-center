using CommandCenter.Core.Abstractions;
using CommandCenter.Core.Models;
using Microsoft.Data.Sqlite;

namespace CommandCenter.Infrastructure.Storage;

public sealed class SqliteSessionService : ISessionService
{
    private readonly IStorageService _storageService;

    public SqliteSessionService(IStorageService storageService)
    {
        _storageService = storageService;
    }

    public async Task<ConversationSession> EnsureDefaultSessionAsync(string workspaceId, string workspaceName, CancellationToken cancellationToken = default)
    {
        var sessions = await GetSessionsAsync(workspaceId, cancellationToken);
        if (sessions.Count > 0)
        {
            return sessions[0];
        }

        return await CreateSessionAsync(
            workspaceId,
            workspaceName,
            $"{workspaceName} Session",
            cancellationToken);
    }

    public async Task<IReadOnlyList<ConversationSession>> GetSessionsAsync(string workspaceId, CancellationToken cancellationToken = default)
    {
        await _storageService.InitializeAsync(cancellationToken);

        var sessions = new List<ConversationSession>();
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);

        var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT
                s.id,
                s.workspace_id,
                s.title,
                s.created_utc,
                s.updated_utc,
                s.is_temporary,
                (SELECT COUNT(*) FROM conversation_messages WHERE session_id = s.id),
                (SELECT COUNT(*) FROM agent_runs WHERE session_id = s.id),
                (SELECT COUNT(*) FROM terminal_runs WHERE session_id = s.id),
                (SELECT COUNT(*) FROM logs WHERE session_id = s.id),
                (SELECT body FROM conversation_messages WHERE session_id = s.id ORDER BY created_utc DESC, id DESC LIMIT 1),
                (SELECT status FROM agent_runs WHERE session_id = s.id ORDER BY created_utc DESC LIMIT 1),
                (SELECT status FROM terminal_runs WHERE session_id = s.id ORDER BY created_utc DESC LIMIT 1)
            FROM sessions s
            WHERE workspace_id = $workspaceId
            ORDER BY s.updated_utc DESC;
            """;
        command.Parameters.AddWithValue("$workspaceId", workspaceId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            sessions.Add(new ConversationSession
            {
                Id = reader.GetString(0),
                WorkspaceId = reader.GetString(1),
                Title = reader.GetString(2),
                CreatedAt = DateTimeOffset.Parse(reader.GetString(3)),
                UpdatedAt = DateTimeOffset.Parse(reader.GetString(4)),
                IsTemporary = reader.GetInt64(5) == 1,
                MessageCount = reader.GetInt32(6),
                AgentRunCount = reader.GetInt32(7),
                TerminalRunCount = reader.GetInt32(8),
                LogCount = reader.GetInt32(9),
                LastMessagePreview = reader.IsDBNull(10) ? null : reader.GetString(10),
                LastAgentStatus = reader.IsDBNull(11) ? null : reader.GetString(11),
                LastTerminalStatus = reader.IsDBNull(12) ? null : reader.GetString(12)
            });
        }

        return sessions;
    }

    public async Task<ConversationSession> CreateSessionAsync(
        string workspaceId,
        string workspaceName,
        string? title = null,
        CancellationToken cancellationToken = default)
    {
        await _storageService.InitializeAsync(cancellationToken);

        var now = DateTimeOffset.UtcNow;
        var session = new ConversationSession
        {
            Id = Guid.NewGuid().ToString("N"),
            WorkspaceId = workspaceId,
            Title = string.IsNullOrWhiteSpace(title) ? $"{workspaceName} {now.LocalDateTime:g}" : title.Trim(),
            CreatedAt = now,
            UpdatedAt = now,
            IsTemporary = false,
            MessageCount = 0,
            AgentRunCount = 0,
            TerminalRunCount = 0,
            LogCount = 0
        };

        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);

        var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO sessions (id, workspace_id, title, is_temporary, created_utc, updated_utc)
            VALUES ($id, $workspaceId, $title, $isTemporary, $createdUtc, $updatedUtc);
            """;
        command.Parameters.AddWithValue("$id", session.Id);
        command.Parameters.AddWithValue("$workspaceId", session.WorkspaceId);
        command.Parameters.AddWithValue("$title", session.Title);
        command.Parameters.AddWithValue("$isTemporary", session.IsTemporary ? 1 : 0);
        command.Parameters.AddWithValue("$createdUtc", session.CreatedAt.ToString("O"));
        command.Parameters.AddWithValue("$updatedUtc", session.UpdatedAt.ToString("O"));

        await command.ExecuteNonQueryAsync(cancellationToken);
        return session;
    }

    public async Task RenameSessionAsync(string sessionId, string title, CancellationToken cancellationToken = default)
    {
        await _storageService.InitializeAsync(cancellationToken);

        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);

        var command = connection.CreateCommand();
        command.CommandText =
            """
            UPDATE sessions
            SET title = $title,
                updated_utc = $updatedUtc
            WHERE id = $sessionId;
            """;
        command.Parameters.AddWithValue("$title", title.Trim());
        command.Parameters.AddWithValue("$updatedUtc", DateTimeOffset.UtcNow.ToString("O"));
        command.Parameters.AddWithValue("$sessionId", sessionId);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task DeleteSessionAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        await _storageService.InitializeAsync(cancellationToken);

        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);

        var deleteMessagesCommand = connection.CreateCommand();
        deleteMessagesCommand.CommandText =
            """
            DELETE FROM conversation_messages
            WHERE session_id = $sessionId;
            """;
        deleteMessagesCommand.Parameters.AddWithValue("$sessionId", sessionId);
        await deleteMessagesCommand.ExecuteNonQueryAsync(cancellationToken);

        var deleteAgentRunEventsCommand = connection.CreateCommand();
        deleteAgentRunEventsCommand.CommandText =
            """
            DELETE FROM agent_run_events
            WHERE run_id IN (SELECT id FROM agent_runs WHERE session_id = $sessionId);
            """;
        deleteAgentRunEventsCommand.Parameters.AddWithValue("$sessionId", sessionId);
        await deleteAgentRunEventsCommand.ExecuteNonQueryAsync(cancellationToken);

        var deleteAgentRunsCommand = connection.CreateCommand();
        deleteAgentRunsCommand.CommandText =
            """
            DELETE FROM agent_runs
            WHERE session_id = $sessionId;
            """;
        deleteAgentRunsCommand.Parameters.AddWithValue("$sessionId", sessionId);
        await deleteAgentRunsCommand.ExecuteNonQueryAsync(cancellationToken);

        var deleteTerminalOutputCommand = connection.CreateCommand();
        deleteTerminalOutputCommand.CommandText =
            """
            DELETE FROM terminal_output_entries
            WHERE run_id IN (SELECT id FROM terminal_runs WHERE session_id = $sessionId);
            """;
        deleteTerminalOutputCommand.Parameters.AddWithValue("$sessionId", sessionId);
        await deleteTerminalOutputCommand.ExecuteNonQueryAsync(cancellationToken);

        var deleteTerminalRunsCommand = connection.CreateCommand();
        deleteTerminalRunsCommand.CommandText =
            """
            DELETE FROM terminal_runs
            WHERE session_id = $sessionId;
            """;
        deleteTerminalRunsCommand.Parameters.AddWithValue("$sessionId", sessionId);
        await deleteTerminalRunsCommand.ExecuteNonQueryAsync(cancellationToken);

        var deleteLogsCommand = connection.CreateCommand();
        deleteLogsCommand.CommandText =
            """
            DELETE FROM logs
            WHERE session_id = $sessionId;
            """;
        deleteLogsCommand.Parameters.AddWithValue("$sessionId", sessionId);
        await deleteLogsCommand.ExecuteNonQueryAsync(cancellationToken);

        var deleteSessionCommand = connection.CreateCommand();
        deleteSessionCommand.CommandText =
            """
            DELETE FROM sessions
            WHERE id = $sessionId;
            """;
        deleteSessionCommand.Parameters.AddWithValue("$sessionId", sessionId);
        await deleteSessionCommand.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ConversationMessage>> GetMessagesAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        await _storageService.InitializeAsync(cancellationToken);

        var messages = new List<ConversationMessage>();
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);

        var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT author, body, is_from_assistant, created_utc
            FROM conversation_messages
            WHERE session_id = $sessionId
            ORDER BY created_utc ASC, id ASC;
            """;
        command.Parameters.AddWithValue("$sessionId", sessionId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            messages.Add(new ConversationMessage
            {
                Author = reader.GetString(0),
                Body = reader.GetString(1),
                IsFromAssistant = reader.GetInt64(2) == 1,
                Timestamp = DateTimeOffset.Parse(reader.GetString(3))
            });
        }

        return messages;
    }

    public async Task AddMessageAsync(string sessionId, ConversationMessage message, CancellationToken cancellationToken = default)
    {
        await _storageService.InitializeAsync(cancellationToken);

        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);

        var messageCommand = connection.CreateCommand();
        messageCommand.CommandText =
            """
            INSERT INTO conversation_messages (session_id, author, body, is_from_assistant, created_utc)
            VALUES ($sessionId, $author, $body, $isFromAssistant, $createdUtc);
            """;
        messageCommand.Parameters.AddWithValue("$sessionId", sessionId);
        messageCommand.Parameters.AddWithValue("$author", message.Author);
        messageCommand.Parameters.AddWithValue("$body", message.Body);
        messageCommand.Parameters.AddWithValue("$isFromAssistant", message.IsFromAssistant ? 1 : 0);
        messageCommand.Parameters.AddWithValue("$createdUtc", message.Timestamp.ToString("O"));
        await messageCommand.ExecuteNonQueryAsync(cancellationToken);

        var updateSessionCommand = connection.CreateCommand();
        updateSessionCommand.CommandText =
            """
            UPDATE sessions
            SET updated_utc = $updatedUtc
            WHERE id = $sessionId;
            """;
        updateSessionCommand.Parameters.AddWithValue("$updatedUtc", DateTimeOffset.UtcNow.ToString("O"));
        updateSessionCommand.Parameters.AddWithValue("$sessionId", sessionId);
        await updateSessionCommand.ExecuteNonQueryAsync(cancellationToken);
    }

    private SqliteConnection CreateConnection()
    {
        return new SqliteConnection($"Data Source={_storageService.DatabasePath}");
    }
}
