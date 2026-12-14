// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Application.Abstractions;
using FundamentalScreener.Application.Common;
using FundamentalScreener.Domain.Enums;
using FundamentalScreener.Domain.Services;

namespace FundamentalScreener.Application.Features.Screening;

public sealed record GetCompanyOverviewQuery(string Symbol, string Name = "");

public sealed record CompanyOverviewResult(
    CompanyEnrichmentData Enrichment,
    StockResultDto? ScoredDto);

public sealed class GetCompanyOverviewHandler(
    IScreenerDataSource dataSource,
    FundamentalScoringService scoringService)
{
    public async Task<Result<CompanyOverviewResult>> HandleAsync(
        GetCompanyOverviewQuery query,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query.Symbol))
        {
            return Result<CompanyOverviewResult>.Failure(
                new Error("Company.SymbolRequired", "Company symbol is required."));
        }

        var symbol = query.Symbol.Trim().ToUpperInvariant();
        var data = await dataSource.GetCompanyEnrichmentAsync(symbol, cancellationToken);
        if (data is null)
        {
            return Result<CompanyOverviewResult>.Failure(
                new Error("Company.NotFound", $"Could not load company profile for '{query.Symbol}'."));
        }

        if (!data.SectorPe.HasValue)
        {
            var sectorPe = await dataSource.GetSectorPeAsync(symbol, cancellationToken);
            if (sectorPe.HasValue)
            {
                data = data with { SectorPe = sectorPe };
            }
        }

        StockResultDto? scoredDto = null;
        if (data.Metrics is { } m)
        {
            var score = scoringService.Score(m);
            var displayName = string.IsNullOrWhiteSpace(query.Name) ? symbol : query.Name.Trim();
            scoredDto = new StockResultDto(
                Rank: 0,
                Symbol: symbol,
                Name: displayName,
                CompanyUrl: $"https://www.screener.in/company/{symbol}/",
                CompositeScore: score.CompositeScore,
                Grade: score.Grade.ToDisplayString(),
                GrowthScore: score.GrowthScore,
                ProfitabilityScore: score.ProfitabilityScore,
                ValuationScore: score.ValuationScore,
                BalanceSheetScore: score.BalanceSheetScore,
                CashFlowScore: score.CashFlowScore,
                GovernanceScore: score.GovernanceScore,
                CurrentPrice: m.CurrentPrice,
                MarketCapCr: m.MarketCapCr,
                PriceToEarnings: m.PriceToEarnings,
                PriceToBook: m.PriceToBook,
                DividendYieldPct: m.DividendYieldPct,
                ReturnOnEquityPct: m.ReturnOnEquityPct,
                ReturnOnCapitalEmployedPct: m.ReturnOnCapitalEmployedPct,
                SalesGrowth5YrPct: m.SalesGrowth5YrPct,
                ProfitGrowth5YrPct: m.ProfitGrowth5YrPct,
                DebtCr: m.DebtCr,
                CfoToPat5Yr: data.CfoToPat5Yr,
                PromoterHoldingPct: data.PromoterHoldingPct,
                PledgedPct: data.PledgedPct,
                LatestQuarterPatCr: data.LatestQuarterPatCr,
                IsEnriched: true,
                Pros: data.Pros,
                Cons: data.Cons,
                About: data.About,
                Sector: data.Sector);
        }

        return Result<CompanyOverviewResult>.Success(new CompanyOverviewResult(data, scoredDto));
    }
}
