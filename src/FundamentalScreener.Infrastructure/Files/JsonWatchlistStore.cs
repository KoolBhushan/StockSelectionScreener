// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using System.Text.Json;
using FundamentalScreener.Application.Abstractions;
using FundamentalScreener.Domain.Entities;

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
        Dictionary<string, List<WatchlistItem>> result;
        if (!File.Exists(_filePath))
        {
            result = new Dictionary<string, List<WatchlistItem>>(StringComparer.OrdinalIgnoreCase);
            SeedDefaultNifty50(result);
            return result;
        }

        try
        {
            var json = await File.ReadAllTextAsync(_filePath, cancellationToken);
            var trimmed = json.TrimStart();
            if (string.IsNullOrEmpty(trimmed))
            {
                result = new Dictionary<string, List<WatchlistItem>>(StringComparer.OrdinalIgnoreCase);
            }
            else if (trimmed.StartsWith('['))
            {
                // Backwards-compatible migration from legacy flat JSON array
                var legacy = JsonSerializer.Deserialize<List<WatchlistItem>>(trimmed, JsonOptions) ?? [];
                result = new Dictionary<string, List<WatchlistItem>>(StringComparer.OrdinalIgnoreCase)
                {
                    [WatchlistDefaults.DefaultWatchlistName] = legacy
                };
            }
            else
            {
                var dict = JsonSerializer.Deserialize<Dictionary<string, List<WatchlistItem>>>(trimmed, JsonOptions);
                result = dict is not null
                    ? new Dictionary<string, List<WatchlistItem>>(dict, StringComparer.OrdinalIgnoreCase)
                    : new Dictionary<string, List<WatchlistItem>>(StringComparer.OrdinalIgnoreCase);
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            result = new Dictionary<string, List<WatchlistItem>>(StringComparer.OrdinalIgnoreCase);
        }

        SeedDefaultNifty50(result);
        return result;
    }

    private static void SeedDefaultNifty50(Dictionary<string, List<WatchlistItem>> dict)
    {
        if (dict.ContainsKey(Nifty50Constituents.WatchlistName))
            return;

        var now = DateTimeOffset.UtcNow;
        dict[Nifty50Constituents.WatchlistName] = Nifty50Constituents.All
            .Select(x => new WatchlistItem(x.Symbol, x.Name, null, null, now))
            .ToList();
    }
}
