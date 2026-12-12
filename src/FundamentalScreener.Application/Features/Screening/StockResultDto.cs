// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

namespace FundamentalScreener.Application.Features.Screening;

/// <summary>
/// Presentation-ready projection of a scored company.
/// </summary>
public sealed record StockResultDto(
    int Rank,
    string Symbol,
    string Name,
    string CompanyUrl,
    decimal CompositeScore,
    string Grade,
    decimal GrowthScore,
    decimal ProfitabilityScore,
    decimal ValuationScore,
    decimal BalanceSheetScore,
    decimal CashFlowScore,
    decimal GovernanceScore,
    decimal? CurrentPrice,
    decimal? MarketCapCr,
    decimal? PriceToEarnings,
    decimal? PriceToBook,
    decimal? DividendYieldPct,
    decimal? ReturnOnEquityPct,
    decimal? ReturnOnCapitalEmployedPct,
    decimal? SalesGrowth5YrPct,
    decimal? ProfitGrowth5YrPct,
    decimal? DebtCr,
    decimal? CfoToPat5Yr,
    decimal? PromoterHoldingPct,
    decimal? PledgedPct,
    decimal? LatestQuarterPatCr,
    bool IsEnriched,
    IReadOnlyList<string> Pros,
    IReadOnlyList<string> Cons,
    string? About = null,
    string? Sector = null);
