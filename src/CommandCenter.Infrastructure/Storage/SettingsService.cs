using System.Text.Json;
using CommandCenter.Core.Abstractions;
using CommandCenter.Core.Models;

namespace CommandCenter.Infrastructure.Storage;

public sealed class SettingsService : ISettingsService
{
    private const string SettingsKey = "app.settings";
    private readonly IStorageService _storageService;

    public SettingsService(IStorageService storageService)
    {
        _storageService = storageService;
    }

    public async Task<AppSettings> LoadAsync(CancellationToken cancellationToken = default)
    {
        var raw = await _storageService.GetSettingAsync(SettingsKey, cancellationToken);

        if (string.IsNullOrWhiteSpace(raw))
        {
            return new AppSettings();
        }

        return JsonSerializer.Deserialize<AppSettings>(raw) ?? new AppSettings();
    }

    public async Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default)
    {
        var raw = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = false });
        await _storageService.UpsertSettingAsync(SettingsKey, raw, cancellationToken);
    }
}

