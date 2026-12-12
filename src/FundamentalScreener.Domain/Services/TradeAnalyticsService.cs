// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Domain.Entities;
using FundamentalScreener.Domain.Enums;
using FundamentalScreener.Domain.ValueObjects;

namespace FundamentalScreener.Domain.Services;

/// <summary>
/// Pure domain service for computing per-trade P&L, R-multiples, stop-loss alerts,
/// and portfolio-level performance attribution.
/// </summary>
public static class TradeAnalyticsService
{
    public static TradeMetrics EvaluateTrade(TradeEntry trade, decimal? latestPrice)
    {
        var exitedQty = trade.Exits.Sum(e => e.Quantity);
        var remainingQty = Math.Max(0, trade.Quantity - exitedQty);
        var deployedCapital = Math.Round(remainingQty * trade.EntryPrice, 2);

        var initialRiskPerShare = Math.Max(0m, trade.EntryPrice - trade.InitialStopLoss);
        var initialRiskAmount = Math.Round(initialRiskPerShare * trade.Quantity, 2);

        // Once trailing stop moves at or above entry, initial downside risk to entry capital is 0
        var openRiskPerShare = Math.Max(0m, trade.EntryPrice - trade.CurrentStopLoss);
        var openRiskAmount = Math.Round(remainingQty * openRiskPerShare, 2);

        var realizedPnL = Math.Round(
            trade.Exits.Sum(e => (e.ExitPrice - trade.EntryPrice) * e.Quantity - e.Charges),
            2);

        decimal? unrealizedPnL = null;
        decimal? unrealizedPnLPct = null;
        if (latestPrice.HasValue && remainingQty > 0)
        {
            unrealizedPnL = Math.Round((latestPrice.Value - trade.EntryPrice) * remainingQty, 2);
            if (trade.EntryPrice > 0m)
            {
                unrealizedPnLPct = Math.Round(((latestPrice.Value - trade.EntryPrice) / trade.EntryPrice) * 100m, 2);
            }
        }

        var realizedRMultiple = initialRiskAmount > 0m
            ? Math.Round(realizedPnL / initialRiskAmount, 2)
            : 0m;

        var isStopLossHit = remainingQty > 0 && latestPrice.HasValue && latestPrice.Value <= trade.CurrentStopLoss;

        return new TradeMetrics(
            Trade: trade,
            RemainingQuantity: remainingQty,
            ExitedQuantity: exitedQty,
            DeployedCapital: deployedCapital,
            OpenRiskAmount: openRiskAmount,
            InitialRiskAmount: initialRiskAmount,
            RealizedPnL: realizedPnL,
            UnrealizedPnL: unrealizedPnL,
            UnrealizedPnLPct: unrealizedPnLPct,
            LatestPrice: latestPrice,
            RealizedRMultiple: realizedRMultiple,
            IsStopLossHit: isStopLossHit);
    }

    public static PortfolioSummary SummarizePortfolio(
        IReadOnlyList<TradeEntry> trades,
        IReadOnlyDictionary<string, decimal> latestPrices)
    {
        var caseInsensitivePrices = latestPrices is Dictionary<string, decimal> dict &&
                                    dict.Comparer == StringComparer.OrdinalIgnoreCase
            ? latestPrices
            : new Dictionary<string, decimal>(latestPrices, StringComparer.OrdinalIgnoreCase);

        var metrics = trades
            .Select(t =>
            {
                decimal? cmp = caseInsensitivePrices.TryGetValue(t.Symbol, out var price) ? price : null;
                return EvaluateTrade(t, cmp);
            })
            .ToList();

        var openMetrics = metrics.Where(m => m.RemainingQuantity > 0).ToList();
        var closedMetrics = metrics.Where(m => m.Trade.Status is TradeStatus.Closed or TradeStatus.StoppedOut).ToList();

        var totalDeployed = Math.Round(openMetrics.Sum(m => m.DeployedCapital), 2);
        var totalOpenRisk = Math.Round(openMetrics.Sum(m => m.OpenRiskAmount), 2);
        var totalRealized = Math.Round(metrics.Sum(m => m.RealizedPnL), 2);
        var totalUnrealized = Math.Round(openMetrics.Sum(m => m.UnrealizedPnL ?? 0m), 2);

        var winningClosed = closedMetrics.Count(m => m.RealizedPnL > 0m);
        var winRate = closedMetrics.Count > 0
            ? Math.Round((decimal)winningClosed / closedMetrics.Count * 100m, 1)
            : 0m;

        var grossProfit = closedMetrics.Where(m => m.RealizedPnL > 0m).Sum(m => m.RealizedPnL);
        var grossLoss = Math.Abs(closedMetrics.Where(m => m.RealizedPnL < 0m).Sum(m => m.RealizedPnL));
        var profitFactor = grossLoss > 0m
            ? Math.Round(grossProfit / grossLoss, 2)
            : (grossProfit > 0m ? 99.99m : 0m);

        var avgR = closedMetrics.Count > 0
            ? Math.Round(closedMetrics.Average(m => m.RealizedRMultiple), 2)
            : 0m;

        var stopAlerts = openMetrics.Count(m => m.IsStopLossHit);

        var byWatchlist = BuildAttribution(metrics, m => m.Trade.WatchlistName);
        var byTechStrategy = BuildAttribution(metrics, m => m.Trade.TechnicalStrategy.ToString());

        return new PortfolioSummary(
            Trades: metrics,
            TotalDeployedCapital: totalDeployed,
            TotalOpenRiskAmount: totalOpenRisk,
            TotalRealizedPnL: totalRealized,
            TotalUnrealizedPnL: totalUnrealized,
            OpenTradesCount: openMetrics.Count,
            ClosedTradesCount: closedMetrics.Count,
            WinningTradesCount: winningClosed,
            WinRatePct: winRate,
            ProfitFactor: profitFactor,
            AverageRMultiple: avgR,
            StopLossAlertsCount: stopAlerts,
            ByWatchlist: byWatchlist,
            ByTechnicalStrategy: byTechStrategy);
    }

    private static IReadOnlyList<StrategyAttributionRow> BuildAttribution(
        IReadOnlyList<TradeMetrics> metrics,
        Func<TradeMetrics, string> keySelector)
    {
        return metrics
            .GroupBy(keySelector, StringComparer.OrdinalIgnoreCase)
            .Select(g =>
            {
                var closed = g.Where(m => m.Trade.Status is TradeStatus.Closed or TradeStatus.StoppedOut).ToList();
                var wins = closed.Count(m => m.RealizedPnL > 0m);
                var winRate = closed.Count > 0 ? Math.Round((decimal)wins / closed.Count * 100m, 1) : 0m;
                var realized = Math.Round(g.Sum(m => m.RealizedPnL), 2);
                var avgR = closed.Count > 0 ? Math.Round(closed.Average(m => m.RealizedRMultiple), 2) : 0m;

                return new StrategyAttributionRow(
                    GroupName: g.Key,
                    TotalTrades: g.Count(),
                    ClosedTrades: closed.Count,
                    WinningTrades: wins,
                    WinRatePct: winRate,
                    RealizedPnL: realized,
                    AverageRMultiple: avgR);
            })
            .OrderByDescending(r => r.RealizedPnL)
            .ToList();
    }
}
