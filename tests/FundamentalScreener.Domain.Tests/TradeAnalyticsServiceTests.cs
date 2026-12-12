// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Domain.Entities;
using FundamentalScreener.Domain.Enums;
using FundamentalScreener.Domain.Services;
using Xunit;

namespace FundamentalScreener.Domain.Tests;

public sealed class TradeAnalyticsServiceTests
{
    [Fact]
    public void EvaluateTrade_OpenPositionAboveStop_ComputesCapitalRiskAndUnrealizedPnL()
    {
        var trade = CreateTrade(
            symbol: "INFY",
            entryPrice: 1500m,
            qty: 10,
            initialStop: 1450m,
            currentStop: 1450m);

        var metrics = TradeAnalyticsService.EvaluateTrade(trade, latestPrice: 1560m);

        Assert.Equal(10, metrics.RemainingQuantity);
        Assert.Equal(0, metrics.ExitedQuantity);
        Assert.Equal(15000m, metrics.DeployedCapital);
        Assert.Equal(500m, metrics.InitialRiskAmount);
        Assert.Equal(500m, metrics.OpenRiskAmount);
        Assert.Equal(0m, metrics.RealizedPnL);
        Assert.Equal(600m, metrics.UnrealizedPnL);
        Assert.Equal(4.00m, metrics.UnrealizedPnLPct);
        Assert.False(metrics.IsStopLossHit);
    }

    [Fact]
    public void EvaluateTrade_LatestPriceAtOrBelowCurrentStop_FlagsStopLossHit()
    {
        var trade = CreateTrade(
            symbol: "TCS",
            entryPrice: 3800m,
            qty: 5,
            initialStop: 3650m,
            currentStop: 3700m);

        var metrics = TradeAnalyticsService.EvaluateTrade(trade, latestPrice: 3695m);

        Assert.True(metrics.IsStopLossHit);
        Assert.Equal(-525m, metrics.UnrealizedPnL);
    }

    [Fact]
    public void EvaluateTrade_PartialExitAt2RWithTrailingStopAboveEntry_ZeroesOpenRisk()
    {
        var tradeId = Guid.NewGuid();
        var exit = new TradeExit(
            Guid.NewGuid(),
            tradeId,
            DateTimeOffset.UtcNow,
            ExitPrice: 220m,
            Quantity: 50,
            Reason: ExitReason.Target2R,
            Charges: 25m);

        var trade = new TradeEntry(
            Id: tradeId,
            Symbol: "BEL",
            CompanyName: "Bharat Electronics",
            WatchlistName: "GARP (Growth at Reasonable Price)",
            TechnicalStrategy: TechnicalStrategyType.SwingEmaPullback,
            EntryDateUtc: DateTimeOffset.UtcNow.AddDays(-5),
            EntryPrice: 200m,
            Quantity: 100,
            InitialStopLoss: 190m,
            CurrentStopLoss: 205m, // Trailing stop raised above entry
            Target2R: 220m,
            Target3R: 230m,
            FundamentalScoreAtEntry: 84.5m,
            GradeAtEntry: "A",
            EntryNotes: null,
            Status: TradeStatus.PartiallyClosed,
            Exits: [exit]);

        var metrics = TradeAnalyticsService.EvaluateTrade(trade, latestPrice: 225m);

        Assert.Equal(50, metrics.RemainingQuantity);
        Assert.Equal(50, metrics.ExitedQuantity);
        Assert.Equal(10000m, metrics.DeployedCapital);
        Assert.Equal(0m, metrics.OpenRiskAmount);
        Assert.Equal(975m, metrics.RealizedPnL); // (220 - 200) * 50 - 25
        Assert.Equal(1250m, metrics.UnrealizedPnL); // (225 - 200) * 50
        Assert.Equal(0.98m, metrics.RealizedRMultiple); // 975 / 1000
        Assert.False(metrics.IsStopLossHit);
    }

    [Fact]
    public void SummarizePortfolio_MixedClosedAndOpenTrades_ComputesWinRateProfitFactorAndAttribution()
    {
        var winId = Guid.NewGuid();
        var winTrade = CreateTrade(
            id: winId,
            symbol: "INFY",
            watchlist: "Quality Compounder",
            strategy: TechnicalStrategyType.SwingEmaPullback,
            entryPrice: 1000m,
            qty: 10,
            initialStop: 950m,
            currentStop: 950m,
            status: TradeStatus.Closed,
            exits:
            [
                new TradeExit(Guid.NewGuid(), winId, DateTimeOffset.UtcNow, 1100m, 10, ExitReason.Target2R, 0m)
            ]);

        var lossId = Guid.NewGuid();
        var lossTrade = CreateTrade(
            id: lossId,
            symbol: "COALINDIA",
            watchlist: "Dividend Yield",
            strategy: TechnicalStrategyType.ShortTermStage2Trend,
            entryPrice: 400m,
            qty: 10,
            initialStop: 380m,
            currentStop: 380m,
            status: TradeStatus.StoppedOut,
            exits:
            [
                new TradeExit(Guid.NewGuid(), lossId, DateTimeOffset.UtcNow, 380m, 10, ExitReason.InitialStopLossHit, 0m)
            ]);

        var openTrade = CreateTrade(
            symbol: "TRENT",
            watchlist: "Quality Compounder",
            strategy: TechnicalStrategyType.SwingEmaPullback,
            entryPrice: 5000m,
            qty: 2,
            initialStop: 4800m,
            currentStop: 4850m,
            status: TradeStatus.Open);

        var summary = TradeAnalyticsService.SummarizePortfolio(
            [winTrade, lossTrade, openTrade],
            new Dictionary<string, decimal> { ["trent"] = 4840m });

        Assert.Equal(10000m, summary.TotalDeployedCapital);
        Assert.Equal(300m, summary.TotalOpenRiskAmount); // (5000 - 4850) * 2
        Assert.Equal(800m, summary.TotalRealizedPnL); // +1000 - 200
        Assert.Equal(-320m, summary.TotalUnrealizedPnL); // (4840 - 5000) * 2
        Assert.Equal(1, summary.OpenTradesCount);
        Assert.Equal(2, summary.ClosedTradesCount);
        Assert.Equal(1, summary.WinningTradesCount);
        Assert.Equal(50.0m, summary.WinRatePct);
        Assert.Equal(5.00m, summary.ProfitFactor); // 1000 / 200
        Assert.Equal(0.50m, summary.AverageRMultiple); // (+2R + -1R) / 2
        Assert.Equal(1, summary.StopLossAlertsCount); // TRENT 4840 <= 4850
        Assert.Equal(2, summary.ByWatchlist.Count);
        Assert.Equal("Quality Compounder", summary.ByWatchlist[0].GroupName);
        Assert.Equal(1000m, summary.ByWatchlist[0].RealizedPnL);
    }

    private static TradeEntry CreateTrade(
        string symbol,
        decimal entryPrice,
        int qty,
        decimal initialStop,
        decimal currentStop,
        string watchlist = "Quality Compounder",
        TechnicalStrategyType strategy = TechnicalStrategyType.SwingEmaPullback,
        TradeStatus status = TradeStatus.Open,
        IReadOnlyList<TradeExit>? exits = null,
        Guid? id = null) =>
        new(
            Id: id ?? Guid.NewGuid(),
            Symbol: symbol,
            CompanyName: symbol,
            WatchlistName: watchlist,
            TechnicalStrategy: strategy,
            EntryDateUtc: DateTimeOffset.UtcNow.AddDays(-1),
            EntryPrice: entryPrice,
            Quantity: qty,
            InitialStopLoss: initialStop,
            CurrentStopLoss: currentStop,
            Target2R: entryPrice + 2m * (entryPrice - initialStop),
            Target3R: entryPrice + 3m * (entryPrice - initialStop),
            FundamentalScoreAtEntry: 80m,
            GradeAtEntry: "A",
            EntryNotes: null,
            Status: status,
            Exits: exits ?? []);
}
