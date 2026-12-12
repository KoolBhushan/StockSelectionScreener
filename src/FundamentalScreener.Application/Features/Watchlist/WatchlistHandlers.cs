// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Application.Abstractions;
using FundamentalScreener.Application.Common;

namespace FundamentalScreener.Application.Features.Watchlist;

public sealed class GetWatchlistHandler(IWatchlistStore store)
{
    public Task<IReadOnlyList<WatchlistItem>> HandleAsync(CancellationToken cancellationToken = default) =>
        HandleAsync(null, cancellationToken);

    public Task<IReadOnlyList<WatchlistItem>> HandleAsync(
        string? watchlistName,
        CancellationToken cancellationToken = default) =>
        store.GetAllAsync(WatchlistDefaults.Normalize(watchlistName), cancellationToken);

    public Task<IReadOnlyList<string>> GetWatchlistNamesAsync(CancellationToken cancellationToken = default) =>
        store.GetWatchlistNamesAsync(cancellationToken);
}

public sealed record SaveToWatchlistCommand(
    string Symbol,
    string Name,
    decimal? FundamentalScore,
    string? Grade,
    string? WatchlistName = null);

public sealed class SaveToWatchlistHandler(IWatchlistStore store)
{
    public async Task<Result<IReadOnlyList<WatchlistItem>>> HandleAsync(
        SaveToWatchlistCommand command,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.Symbol) || string.IsNullOrWhiteSpace(command.Name))
        {
            return Result<IReadOnlyList<WatchlistItem>>.Failure(
                new Error("Watchlist.InvalidItem", "Stock symbol and name are required."));
        }

        var watchlistName = WatchlistDefaults.Normalize(command.WatchlistName);
        var items = (await store.GetAllAsync(watchlistName, cancellationToken)).ToList();
        var symbol = command.Symbol.Trim().ToUpperInvariant();
        var updated = new WatchlistItem(
            symbol,
            command.Name.Trim(),
            command.FundamentalScore,
            command.Grade,
            DateTimeOffset.UtcNow);

        var idx = items.FindIndex(i => i.Symbol.Equals(symbol, StringComparison.OrdinalIgnoreCase));
        if (idx >= 0)
            items[idx] = updated;
        else
            items.Insert(0, updated);

        await store.SaveAllAsync(watchlistName, items, cancellationToken);
        return Result<IReadOnlyList<WatchlistItem>>.Success(items.AsReadOnly());
    }
}

public sealed record RemoveFromWatchlistCommand(string Symbol, string? WatchlistName = null);

public sealed class RemoveFromWatchlistHandler(IWatchlistStore store)
{
    public async Task<Result<IReadOnlyList<WatchlistItem>>> HandleAsync(
        RemoveFromWatchlistCommand command,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.Symbol))
        {
            return Result<IReadOnlyList<WatchlistItem>>.Failure(
                new Error("Watchlist.SymbolRequired", "Symbol is required."));
        }

        var watchlistName = WatchlistDefaults.Normalize(command.WatchlistName);
        var items = (await store.GetAllAsync(watchlistName, cancellationToken)).ToList();
        items.RemoveAll(i => i.Symbol.Equals(command.Symbol.Trim(), StringComparison.OrdinalIgnoreCase));
        await store.SaveAllAsync(watchlistName, items, cancellationToken);

        return Result<IReadOnlyList<WatchlistItem>>.Success(items.AsReadOnly());
    }
}
