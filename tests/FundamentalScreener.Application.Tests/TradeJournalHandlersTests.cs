// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Application.Abstractions;
using FundamentalScreener.Application.Features.Journal;
using FundamentalScreener.Domain.Entities;
using FundamentalScreener.Domain.Enums;
using FundamentalScreener.Domain.ValueObjects;
using Xunit;

namespace FundamentalScreener.Application.Tests;

public sealed class TradeJournalHandlersTests
{
    [Fact]
    public async Task LogEntryAndPartialThenStopExit_TransitionsStatusCleanly()
    {
        var store = new InMemoryTradeJournalStore();
        var logEntry = new LogTradeEntryHandler(store);
        var logExit = new LogTradeExitHandler(store);
        var updateStop = new UpdateTrailingStopHandler(store);

        var entryResult = await logEntry.HandleAsync(new LogTradeEntryCommand(
            Symbol: "infy",
            CompanyName: "Infosys Ltd",
            WatchlistName: "GARP (Growth at Reasonable Price)",
            TechnicalStrategy: TechnicalStrategyType.SwingEmaPullback,
            EntryPrice: 1500m,
            Quantity: 20,
            InitialStopLoss: 1450m));

        Assert.True(entryResult.IsSuccess);
        var trade = entryResult.Value!;
        Assert.Equal("INFY", trade.Symbol);
        Assert.Equal(1600m, trade.Target2R);
        Assert.Equal(1650m, trade.Target3R);
        Assert.Equal(TradeStatus.Open, trade.Status);

        // Partial exit of 10 shares at 2R
        var partialResult = await logExit.HandleAsync(new LogTradeExitCommand(
            trade.Id,
            ExitPrice: 1600m,
            Quantity: 10,
            Reason: ExitReason.Target2R,
            Charges: 20m));

        Assert.True(partialResult.IsSuccess);
        Assert.Equal(TradeStatus.PartiallyClosed, partialResult.Value!.Status);
        Assert.Single(partialResult.Value.Exits);

        // Raise trailing stop to breakeven
        var stopResult = await updateStop.HandleAsync(new UpdateTrailingStopCommand(trade.Id, 1500m));
        Assert.True(stopResult.IsSuccess);
        Assert.Equal(1500m, stopResult.Value!.CurrentStopLoss);

        // Over-exit rejected
        var invalidExit = await logExit.HandleAsync(new LogTradeExitCommand(
            trade.Id,
            ExitPrice: 1500m,
            Quantity: 15,
            Reason: ExitReason.TrailingStop));
        Assert.False(invalidExit.IsSuccess);

        // Remaining 10 shares hit trailing stop -> StoppedOut
        var finalExit = await logExit.HandleAsync(new LogTradeExitCommand(
            trade.Id,
            ExitPrice: 1500m,
            Quantity: 10,
            Reason: ExitReason.TrailingStop));
        Assert.True(finalExit.IsSuccess);
        Assert.Equal(TradeStatus.StoppedOut, finalExit.Value!.Status);
    }

    [Fact]
    public async Task GetPortfolioSummary_UsesCachedAndLivePrices_DetectsStopLossHits()
    {
        var store = new InMemoryTradeJournalStore();
        var logEntry = new LogTradeEntryHandler(store);
        await logEntry.HandleAsync(new LogTradeEntryCommand(
            Symbol: "TCS",
            CompanyName: "Tata Consultancy Services",
            WatchlistName: "Quality Compounder",
            TechnicalStrategy: TechnicalStrategyType.LongTermQualityStage2,
            EntryPrice: 3800m,
            Quantity: 5,
            InitialStopLoss: 3700m));

        var cache = new StubTechnicalCache();
        var yahoo = new StubYahooFinanceClient(new Dictionary<string, decimal>
        {
            ["TCS"] = 3680m // Below 3700 stop-loss
        });

        var getSummary = new GetPortfolioSummaryHandler(store, cache, yahoo);
        var summary = await getSummary.HandleAsync(refreshLivePrices: false);

        Assert.Equal(1, summary.OpenTradesCount);
        Assert.Equal(1, summary.StopLossAlertsCount);
        Assert.Equal(-600m, summary.TotalUnrealizedPnL);
        Assert.True(summary.Trades[0].IsStopLossHit);
    }

    private sealed class InMemoryTradeJournalStore : ITradeJournalStore
    {
        private readonly List<TradeEntry> _trades = [];

        public Task<IReadOnlyList<TradeEntry>> GetAllAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<TradeEntry>>(_trades.ToList());

        public Task<TradeEntry?> GetByIdAsync(Guid tradeId, CancellationToken cancellationToken) =>
            Task.FromResult(_trades.FirstOrDefault(t => t.Id == tradeId));

        public Task AddTradeAsync(TradeEntry trade, CancellationToken cancellationToken)
        {
            _trades.Insert(0, trade);
            return Task.CompletedTask;
        }

        public Task UpdateStopAndStatusAsync(Guid tradeId, decimal currentStopLoss, TradeStatus status, CancellationToken cancellationToken)
        {
            var idx = _trades.FindIndex(t => t.Id == tradeId);
            if (idx >= 0)
            {
                _trades[idx] = _trades[idx] with { CurrentStopLoss = currentStopLoss, Status = status };
            }
            return Task.CompletedTask;
        }

        public Task AddExitAsync(TradeExit exit, TradeStatus updatedStatus, CancellationToken cancellationToken)
        {
            var idx = _trades.FindIndex(t => t.Id == exit.TradeId);
            if (idx >= 0)
            {
                var current = _trades[idx];
                _trades[idx] = current with { Status = updatedStatus, Exits = [.. current.Exits, exit] };
            }
            return Task.CompletedTask;
        }

        public Task DeleteTradeAsync(Guid tradeId, CancellationToken cancellationToken)
        {
            _trades.RemoveAll(t => t.Id == tradeId);
            return Task.CompletedTask;
        }
    }

    private sealed class StubTechnicalCache : ITechnicalCache
    {
        private readonly Dictionary<string, IReadOnlyList<OhlcvBar>> _bars = new(StringComparer.OrdinalIgnoreCase);

        public Task<IReadOnlyList<OhlcvBar>?> GetBarsAsync(string cacheKey, CancellationToken cancellationToken) =>
            Task.FromResult(_bars.TryGetValue(cacheKey, out var value) ? value : null);

        public Task SetBarsAsync(string cacheKey, IReadOnlyList<OhlcvBar> bars, TimeSpan ttl, CancellationToken cancellationToken)
        {
            _bars[cacheKey] = bars;
            return Task.CompletedTask;
        }
    }

    private sealed class StubYahooFinanceClient(IReadOnlyDictionary<string, decimal> prices) : IYahooFinanceClient
    {
        public Task<IReadOnlyList<OhlcvBar>> GetHistoricalBarsAsync(string symbol, string range, CancellationToken cancellationToken)
        {
            var close = prices.TryGetValue(symbol, out var p) ? p : 100m;
            IReadOnlyList<OhlcvBar> bars =
            [
                new OhlcvBar(DateOnly.FromDateTime(DateTime.UtcNow), close, close, close, close, 1000)
            ];
            return Task.FromResult(bars);
        }
    }
}
