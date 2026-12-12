// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using System.Text.Json;
using FundamentalScreener.Application.Abstractions;
using FundamentalScreener.Domain.ValueObjects;

namespace FundamentalScreener.Infrastructure.Files;

public sealed class JsonFileTechnicalCache : ITechnicalCache
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false
    };

    private readonly string _cacheDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "FundamentalScreener",
        "ta-cache");

    public async Task<IReadOnlyList<OhlcvBar>?> GetBarsAsync(
        string cacheKey,
        CancellationToken cancellationToken)
    {
        var path = GetPath(cacheKey);
        if (!File.Exists(path))
            return null;

        try
        {
            await using var stream = File.OpenRead(path);
            var entry = await JsonSerializer.DeserializeAsync<TechnicalCacheEntry>(stream, JsonOptions, cancellationToken);
            if (entry is null || DateTimeOffset.UtcNow >= entry.ExpiresAtUtc)
            {
                TryDelete(path);
                return null;
            }

            return entry.Bars;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            TryDelete(path);
            return null;
        }
    }

    public async Task SetBarsAsync(
        string cacheKey,
        IReadOnlyList<OhlcvBar> bars,
        TimeSpan ttl,
        CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(_cacheDirectory);
        var path = GetPath(cacheKey);
        var entry = new TechnicalCacheEntry(
            DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow.Add(ttl),
            bars);

        await using var stream = File.Create(path);
        await JsonSerializer.SerializeAsync(stream, entry, JsonOptions, cancellationToken);
    }

    private string GetPath(string cacheKey)
    {
        var safe = Path.GetFileName(cacheKey);
        return Path.Combine(_cacheDirectory, $"{safe}.json");
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch
        {
            // Ignore cleanup failure.
        }
    }

    private sealed record TechnicalCacheEntry(
        DateTimeOffset CachedAtUtc,
        DateTimeOffset ExpiresAtUtc,
        IReadOnlyList<OhlcvBar> Bars);
}
