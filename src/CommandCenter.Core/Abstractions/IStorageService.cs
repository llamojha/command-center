namespace CommandCenter.Core.Abstractions;

public interface IStorageService
{
    string DatabasePath { get; }

    Task InitializeAsync(CancellationToken cancellationToken = default);

    Task<string?> GetSettingAsync(string key, CancellationToken cancellationToken = default);

    Task UpsertSettingAsync(string key, string value, CancellationToken cancellationToken = default);
}

