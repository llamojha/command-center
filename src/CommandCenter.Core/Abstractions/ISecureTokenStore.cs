namespace CommandCenter.Core.Abstractions;

public interface ISecureTokenStore
{
    Task SaveAsync(string resource, string userName, string secret, CancellationToken cancellationToken = default);

    Task<string?> GetAsync(string resource, string userName, CancellationToken cancellationToken = default);

    Task DeleteAsync(string resource, string userName, CancellationToken cancellationToken = default);
}

