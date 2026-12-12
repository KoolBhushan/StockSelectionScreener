// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

namespace FundamentalScreener.Domain.ValueObjects;

/// <summary>
/// Immutable snapshot of fundamental metrics for an Indian listed company.
/// </summary>
public sealed record FundamentalMetrics
{
    public decimal? CurrentPrice { get; init; }
    public decimal? MarketCapCr { get; init; }
    public decimal? PriceToEarnings { get; init; }
    public decimal? PriceToBook { get; init; }
    public decimal? DividendYieldPct { get; init; }
    public decimal? ReturnOnEquityPct { get; init; }
    public decimal? ReturnOnCapitalEmployedPct { get; init; }
    public decimal? SalesGrowth5YrPct { get; init; }
    public decimal? ProfitGrowth5YrPct { get; init; }
    public decimal? DebtToEquity { get; init; }
    public decimal? DebtCr { get; init; }
    public decimal? AssetsCr { get; init; }
    public decimal? CurrentRatio { get; init; }
    public decimal? InterestCoverage { get; init; }
    public decimal? OperatingProfitMarginPct { get; init; }
    public decimal? NetProfitMarginPct { get; init; }
    public decimal? PegRatio { get; init; }
    public decimal? PromoterHoldingPct { get; init; }
    public decimal? PledgedPct { get; init; }
    public decimal? CfoToPat5Yr { get; init; }
    public decimal? LatestQuarterPatCr { get; init; }
}
