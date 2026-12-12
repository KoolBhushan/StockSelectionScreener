// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Application.Abstractions;
using FundamentalScreener.Application.Features.Technicals;
using FundamentalScreener.Domain.Services;
using FundamentalScreener.Domain.ValueObjects;
using Xunit;

namespace FundamentalScreener.Application.Tests;

public sealed class RunTechnicalScanHandlerTests
{
    [Fact]
    public async Task HandleAsync_CachesBarsForSixHoursAndEvaluatesAllStrategies()
    {
        var bars = Enumerable.Range(0, 220)
            .Select(i => new OhlcvBar(new DateOnly(2025, 1, 1).AddDays(i), 100m + i, 102m + i, 99m + i, 101m + i, 100_000))
            .ToList();

        var yahoo = new CountingYahooClient(bars);
        var cache = new InMemoryTechnicalCache();
        var handler = new RunTechnicalScanHandler(
            yahoo,
            new TechnicalIndicatorService(),
            new TechnicalStrategyEvaluator(),
            cache);

        var targets = new[] { new WatchlistItem("TCS", "Tata Consultancy Services", 78m, "A", DateTimeOffset.UtcNow) };

        var first = await handler.HandleAsync(new RunTechnicalScanQuery(targets));
        var second = await handler.HandleAsync(new RunTechnicalScanQuery(targets));
        var bypassed = await handler.HandleAsync(new RunTechnicalScanQuery(targets, BypassCache: true));

        Assert.True(first.IsSuccess);
        Assert.False(first.Value![0].FromCache);
        Assert.Equal(9, first.Value[0].Evaluations.Count);

        Assert.True(second.IsSuccess);
        Assert.True(second.Value![0].FromCache);

        Assert.True(bypassed.IsSuccess);
        Assert.False(bypassed.Value![0].FromCache);
        Assert.Equal(2, yahoo.Calls);
        Assert.Equal(TimeSpan.FromHours(6), cache.LastTtl);
    }

    private sealed class CountingYahooClient(IReadOnlyList<OhlcvBar> bars) : IYahooFinanceClient
    {
        public int Calls { get; private set; }

        public Task<IReadOnlyList<OhlcvBar>> GetHistoricalBarsAsync(
            string symbol,
            string range,
            CancellationToken cancellationToken)
        {
            Calls++;
            return Task.FromResult(bars);
        }
    }

    private sealed class InMemoryTechnicalCache : ITechnicalCache
    {
        private readonly Dictionary<string, IReadOnlyList<OhlcvBar>> _store = [];
        public TimeSpan? LastTtl { get; private set; }

        public Task<IReadOnlyList<OhlcvBar>?> GetBarsAsync(string cacheKey, CancellationToken cancellationToken) =>
            Task.FromResult(_store.TryGetValue(cacheKey, out var val) ? val : null);

        public Task SetBarsAsync(string cacheKey, IReadOnlyList<OhlcvBar> bars, TimeSpan ttl, CancellationToken cancellationToken)
        {
            _store[cacheKey] = bars;
            LastTtl = ttl;
            return Task.CompletedTask;
        }
    }
}
