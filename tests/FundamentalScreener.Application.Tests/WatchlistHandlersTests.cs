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

    private sealed class InMemoryWatchlistStore : IWatchlistStore
    {
        private List<WatchlistItem> _items = [];

        public Task<IReadOnlyList<WatchlistItem>> GetAllAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<WatchlistItem>>(_items.ToList());

        public Task SaveAllAsync(IReadOnlyList<WatchlistItem> items, CancellationToken cancellationToken)
        {
            _items = items.ToList();
            return Task.CompletedTask;
        }
    }
}
