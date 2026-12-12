// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Application.Abstractions;
using FundamentalScreener.Application.Features.Watchlist;
using Xunit;

namespace FundamentalScreener.Application.Tests;

public sealed class WatchlistHandlersTests
{
    [Fact]
    public async Task SaveAndRemove_WatchlistItem_UpdatesStoreCleanly()
    {
        var store = new InMemoryWatchlistStore();
        var save = new SaveToWatchlistHandler(store);
        var get = new GetWatchlistHandler(store);
        var remove = new RemoveFromWatchlistHandler(store);

        var added = await save.HandleAsync(new SaveToWatchlistCommand("tcs", "Tata Consultancy Services", 75.5m, "A"));
        Assert.True(added.IsSuccess);
        Assert.Single(added.Value!);
        Assert.Equal("TCS", added.Value![0].Symbol);

        // Saving same symbol updates rather than duplicates
        await save.HandleAsync(new SaveToWatchlistCommand("TCS", "TCS Ltd", 80m, "A"));
        var all = await get.HandleAsync();
        Assert.Single(all);
        Assert.Equal("TCS Ltd", all[0].Name);

        var afterRemove = await remove.HandleAsync(new RemoveFromWatchlistCommand("TCS"));
        Assert.True(afterRemove.IsSuccess);
        Assert.Empty(afterRemove.Value!);
    }

    [Fact]
    public async Task SaveAndRemove_MultipleWatchlists_KeepsStrategyWatchlistsIsolated()
    {
        var store = new InMemoryWatchlistStore();
        var save = new SaveToWatchlistHandler(store);
        var get = new GetWatchlistHandler(store);
        var remove = new RemoveFromWatchlistHandler(store);

        await save.HandleAsync(new SaveToWatchlistCommand("INFY", "Infosys", 82m, "A+", "GARP (Growth at Reasonable Price)"));
        await save.HandleAsync(new SaveToWatchlistCommand("ITC", "ITC Ltd", 78m, "A", "Dividend Yield"));

        var garp = await get.HandleAsync("GARP (Growth at Reasonable Price)");
        var dividend = await get.HandleAsync("Dividend Yield");
        var names = await get.GetWatchlistNamesAsync();

        Assert.Single(garp);
        Assert.Equal("INFY", garp[0].Symbol);
        Assert.Single(dividend);
        Assert.Equal("ITC", dividend[0].Symbol);
        Assert.Equal(2, names.Count);

        await remove.HandleAsync(new RemoveFromWatchlistCommand("INFY", "GARP (Growth at Reasonable Price)"));
        Assert.Empty(await get.HandleAsync("GARP (Growth at Reasonable Price)"));
        Assert.Single(await get.HandleAsync("Dividend Yield"));
    }

    private sealed class InMemoryWatchlistStore : IWatchlistStore
    {
        private readonly Dictionary<string, List<WatchlistItem>> _watchlists = new(StringComparer.OrdinalIgnoreCase);

        public Task<IReadOnlyList<WatchlistItem>> GetAllAsync(string watchlistName, CancellationToken cancellationToken)
        {
            var key = WatchlistDefaults.Normalize(watchlistName);
            return Task.FromResult<IReadOnlyList<WatchlistItem>>(
                _watchlists.TryGetValue(key, out var list) ? [.. list] : []);
        }

        public Task SaveAllAsync(string watchlistName, IReadOnlyList<WatchlistItem> items, CancellationToken cancellationToken)
        {
            _watchlists[WatchlistDefaults.Normalize(watchlistName)] = [.. items];
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<string>> GetWatchlistNamesAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<string>>(_watchlists.Keys.ToList());
    }
}
