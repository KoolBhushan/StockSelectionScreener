// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using System.Text.Json;
using FundamentalScreener.Application.Abstractions;
using FundamentalScreener.Application.Features.Screening;

namespace FundamentalScreener.Infrastructure.Files;

public sealed class JsonFileScreenCache : IScreenCache
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false
    };

    private readonly string _cacheDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "FundamentalScreener",
        "cache");

    public async Task<IReadOnlyList<StockResultDto>?> GetAsync(
        string cacheKey,
        CancellationToken cancellationToken)
    {
        var path = GetCacheFilePath(cacheKey);
        if (!File.Exists(path))
            return null;

        try
        {
            await using var stream = File.OpenRead(path);
            var entry = await JsonSerializer.DeserializeAsync<CacheEntry>(stream, JsonOptions, cancellationToken);
            if (entry is null || DateTimeOffset.UtcNow >= entry.ExpiresAtUtc)
            {
                TryDelete(path);
                return null;
            }

            return entry.Results;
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

    public async Task SetAsync(
        string cacheKey,
        IReadOnlyList<StockResultDto> results,
        TimeSpan ttl,
        CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(_cacheDirectory);
        var path = GetCacheFilePath(cacheKey);
        var entry = new CacheEntry(
            DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow.Add(ttl),
            results);

        await using var stream = File.Create(path);
        await JsonSerializer.SerializeAsync(stream, entry, JsonOptions, cancellationToken);
    }

    private string GetCacheFilePath(string cacheKey)
    {
        var safeKey = Path.GetFileName(cacheKey);
        return Path.Combine(_cacheDirectory, $"{safeKey}.json");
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
            // Ignore cleanup failure on locked/temp file.
        }
    }

    private sealed record CacheEntry(
        DateTimeOffset CachedAtUtc,
        DateTimeOffset ExpiresAtUtc,
        IReadOnlyList<StockResultDto> Results);
}
