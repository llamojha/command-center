using CommandCenter.Core.Models;

namespace CommandCenter.Core.Abstractions;

public interface ISessionService
{
    Task<ConversationSession> EnsureDefaultSessionAsync(string workspaceId, string workspaceName, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ConversationSession>> GetSessionsAsync(string workspaceId, CancellationToken cancellationToken = default);

    Task<ConversationSession> CreateSessionAsync(string workspaceId, string workspaceName, string? title = null, CancellationToken cancellationToken = default);

    Task RenameSessionAsync(string sessionId, string title, CancellationToken cancellationToken = default);

    Task DeleteSessionAsync(string sessionId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ConversationMessage>> GetMessagesAsync(string sessionId, CancellationToken cancellationToken = default);

    Task AddMessageAsync(string sessionId, ConversationMessage message, CancellationToken cancellationToken = default);
}
