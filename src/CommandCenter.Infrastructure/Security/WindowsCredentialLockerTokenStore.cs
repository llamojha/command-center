using CommandCenter.Core.Abstractions;
using Windows.Security.Credentials;

namespace CommandCenter.Infrastructure.Security;

public sealed class WindowsCredentialLockerTokenStore : ISecureTokenStore
{
    private readonly PasswordVault _vault = new();

    public Task SaveAsync(string resource, string userName, string secret, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            var existing = _vault.Retrieve(resource, userName);
            _vault.Remove(existing);
        }
        catch
        {
        }

        _vault.Add(new PasswordCredential(resource, userName, secret));
        return Task.CompletedTask;
    }

    public Task<string?> GetAsync(string resource, string userName, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            var credential = _vault.Retrieve(resource, userName);
            credential.RetrievePassword();
            return Task.FromResult<string?>(credential.Password);
        }
        catch
        {
            return Task.FromResult<string?>(null);
        }
    }

    public Task DeleteAsync(string resource, string userName, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            var credential = _vault.Retrieve(resource, userName);
            _vault.Remove(credential);
        }
        catch
        {
        }

        return Task.CompletedTask;
    }
}
