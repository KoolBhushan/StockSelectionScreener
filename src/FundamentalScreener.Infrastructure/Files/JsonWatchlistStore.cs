// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using System.Text.Json;
using FundamentalScreener.Application.Abstractions;

namespace FundamentalScreener.Infrastructure.Files;

public sealed class JsonWatchlistStore : IWatchlistStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly string _filePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "FundamentalScreener",
        "watchlist.json");

    public async Task<IReadOnlyList<WatchlistItem>> GetAllAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_filePath))
            return [];

        try
        {
            await using var stream = File.OpenRead(_filePath);
            var items = await JsonSerializer.DeserializeAsync<List<WatchlistItem>>(stream, JsonOptions, cancellationToken);
            return items?.AsReadOnly() ?? (IReadOnlyList<WatchlistItem>)[];
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            return [];
        }
    }

    public async Task SaveAllAsync(IReadOnlyList<WatchlistItem> items, CancellationToken cancellationToken)
    {
        var dir = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrWhiteSpace(dir))
            Directory.CreateDirectory(dir);

        await using var stream = File.Create(_filePath);
        await JsonSerializer.SerializeAsync(stream, items, JsonOptions, cancellationToken);
    }
}
