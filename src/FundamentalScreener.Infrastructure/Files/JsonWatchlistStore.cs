// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using System.Text.Json;
using FundamentalScreener.Application.Abstractions;

namespace FundamentalScreener.Infrastructure.Files;

/// <summary>
/// Persists per-strategy watchlists in a single JSON dictionary file, automatically
/// migrating any legacy flat array watchlist into <see cref="WatchlistDefaults.DefaultWatchlistName"/>.
/// </summary>
public sealed class JsonWatchlistStore : IWatchlistStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly SemaphoreSlim _gate = new(1, 1);

    private readonly string _filePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "FundamentalScreener",
        "watchlist.json");

    public async Task<IReadOnlyList<WatchlistItem>> GetAllAsync(string watchlistName, CancellationToken cancellationToken)
    {
        var key = WatchlistDefaults.Normalize(watchlistName);
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var all = await ReadDictionaryUnsafeAsync(cancellationToken);
            return all.TryGetValue(key, out var list) ? list.AsReadOnly() : [];
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task SaveAllAsync(string watchlistName, IReadOnlyList<WatchlistItem> items, CancellationToken cancellationToken)
    {
        var key = WatchlistDefaults.Normalize(watchlistName);
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var all = await ReadDictionaryUnsafeAsync(cancellationToken);
            all[key] = [.. items];

            var dir = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrWhiteSpace(dir))
                Directory.CreateDirectory(dir);

            await using var stream = File.Create(_filePath);
            await JsonSerializer.SerializeAsync(stream, all, JsonOptions, cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<IReadOnlyList<string>> GetWatchlistNamesAsync(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var all = await ReadDictionaryUnsafeAsync(cancellationToken);
            return all.Keys.ToList().AsReadOnly();
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<Dictionary<string, List<WatchlistItem>>> ReadDictionaryUnsafeAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_filePath))
            return new Dictionary<string, List<WatchlistItem>>(StringComparer.OrdinalIgnoreCase);

        try
        {
            var json = await File.ReadAllTextAsync(_filePath, cancellationToken);
            var trimmed = json.TrimStart();
            if (string.IsNullOrEmpty(trimmed))
                return new Dictionary<string, List<WatchlistItem>>(StringComparer.OrdinalIgnoreCase);

            // Backwards-compatible migration from legacy flat JSON array
            if (trimmed.StartsWith('['))
            {
                var legacy = JsonSerializer.Deserialize<List<WatchlistItem>>(trimmed, JsonOptions) ?? [];
                return new Dictionary<string, List<WatchlistItem>>(StringComparer.OrdinalIgnoreCase)
                {
                    [WatchlistDefaults.DefaultWatchlistName] = legacy
                };
            }

            var dict = JsonSerializer.Deserialize<Dictionary<string, List<WatchlistItem>>>(trimmed, JsonOptions);
            return dict is not null
                ? new Dictionary<string, List<WatchlistItem>>(dict, StringComparer.OrdinalIgnoreCase)
                : new Dictionary<string, List<WatchlistItem>>(StringComparer.OrdinalIgnoreCase);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            return new Dictionary<string, List<WatchlistItem>>(StringComparer.OrdinalIgnoreCase);
        }
    }
}
