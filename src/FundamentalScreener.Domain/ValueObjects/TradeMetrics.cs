// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Domain.Entities;

namespace FundamentalScreener.Domain.ValueObjects;

/// <summary>
/// Computed P&L, remaining size, risk, and stop-loss status for a single trade.
/// </summary>
public sealed record TradeMetrics(
    TradeEntry Trade,
    int RemainingQuantity,
    int ExitedQuantity,
    decimal DeployedCapital,
    decimal OpenRiskAmount,
    decimal InitialRiskAmount,
    decimal RealizedPnL,
    decimal? UnrealizedPnL,
    decimal? UnrealizedPnLPct,
    decimal? LatestPrice,
    decimal RealizedRMultiple,
    bool IsStopLossHit);

/// <summary>
/// Aggregated trade performance grouped by fundamental watchlist or technical strategy.
/// </summary>
public sealed record StrategyAttributionRow(
    string GroupName,
    int TotalTrades,
    int ClosedTrades,
    int WinningTrades,
    decimal WinRatePct,
    decimal RealizedPnL,
    decimal AverageRMultiple);

/// <summary>
/// Portfolio-level KPIs and strategy attribution summary across all journaled trades.
/// </summary>
public sealed record PortfolioSummary(
    IReadOnlyList<TradeMetrics> Trades,
    decimal TotalDeployedCapital,
    decimal TotalOpenRiskAmount,
    decimal TotalRealizedPnL,
    decimal TotalUnrealizedPnL,
    int OpenTradesCount,
    int ClosedTradesCount,
    int WinningTradesCount,
    decimal WinRatePct,
    decimal ProfitFactor,
    decimal AverageRMultiple,
    int StopLossAlertsCount,
    IReadOnlyList<StrategyAttributionRow> ByWatchlist,
    IReadOnlyList<StrategyAttributionRow> ByTechnicalStrategy);
