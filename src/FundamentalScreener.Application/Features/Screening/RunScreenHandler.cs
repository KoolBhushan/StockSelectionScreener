// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using System.Security.Cryptography;
using System.Text;
using FundamentalScreener.Application.Abstractions;
using FundamentalScreener.Application.Common;
using FundamentalScreener.Domain.Entities;
using FundamentalScreener.Domain.Enums;
using FundamentalScreener.Domain.Services;
using FundamentalScreener.Domain.ValueObjects;

namespace FundamentalScreener.Application.Features.Screening;

public sealed class RunScreenHandler(
    IScreenerDataSource dataSource,
    FundamentalScoringService scoringService,
    IScreenCache? screenCache = null,
    INseMarketDataClient? nseClient = null)
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(6);

    public async Task<Result<IReadOnlyList<StockResultDto>>> HandleAsync(
        RunScreenQuery query,
        IProgress<string>? progress = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query.Query))
        {
            return Result<IReadOnlyList<StockResultDto>>.Failure(
                new Error("Screen.QueryRequired", "Please provide a screening query."));
        }

        if (query.MaxStocks <= 0)
        {
            return Result<IReadOnlyList<StockResultDto>>.Failure(
                new Error("Screen.InvalidMaxStocks", "Max stocks must be greater than zero."));
        }

        var cacheKey = BuildCacheKey(query);
        if (!query.BypassCache && screenCache is not null)
        {
            var cached = await screenCache.GetAsync(cacheKey, cancellationToken);
            if (cached is { Count: > 0 })
            {
                progress?.Report($"Loaded {cached.Count} stocks from 6h formula cache.");
                return Result<IReadOnlyList<StockResultDto>>.Success(cached);
            }
        }

        if (!string.IsNullOrWhiteSpace(query.Username) && !string.IsNullOrWhiteSpace(query.Password))
        {
            progress?.Report("Signing in to Screener.in...");
            var loggedIn = await dataSource.LoginAsync(query.Username, query.Password, cancellationToken);
            if (!loggedIn)
            {
                return Result<IReadOnlyList<StockResultDto>>.Failure(
                    new Error("Screen.AuthenticationFailed", "Screener.in login failed. Check your username and password."));
            }
        }

        progress?.Report("Running fundamental screen query...");
        var fetchLimit = GetFetchLimit(query);
        var stocks = (await dataSource.RunScreenAsync(query.Query, fetchLimit, cancellationToken)).ToList();

        if (query.Strategy == StrategyType.Nifty50)
        {
            var niftySymbols = await ResolveNifty50SymbolsAsync(cancellationToken);
            stocks = stocks
                .Where(s => niftySymbols.Contains(s.Symbol))
                .ToList();
        }

        if (stocks.Count == 0)
        {
            return Result<IReadOnlyList<StockResultDto>>.Failure(
                new Error("Screen.NoResults", "No stocks matched the query (or authentication is required)."));
        }

        foreach (var stock in stocks)
        {
            stock.ApplyScore(scoringService.Score(stock.Metrics, query.Weights));
        }

        stocks = [.. stocks.OrderByDescending(s => s.Score!.CompositeScore)];

        if (query.EnrichTopStocks && query.TopNToEnrich > 0)
        {
            var countToEnrich = Math.Min(query.TopNToEnrich, stocks.Count);
            for (var i = 0; i < countToEnrich; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var stock = stocks[i];
                progress?.Report($"Enriching {i + 1}/{countToEnrich}: {stock.Name} ({stock.Symbol})...");

                var enrichment = await dataSource.GetCompanyEnrichmentAsync(stock.Symbol, cancellationToken);
                if (enrichment is not null)
                {
                    stock.ApplyEnrichment(
                        enrichment.CfoToPat5Yr,
                        enrichment.PromoterHoldingPct,
                        enrichment.PledgedPct,
                        enrichment.LatestQuarterPatCr,
                        enrichment.Pros,
                        enrichment.Cons,
                        enrichment.About,
                        enrichment.Sector);

                    stock.ApplyScore(scoringService.Score(stock.Metrics, query.Weights));
                }
            }

            stocks = [.. stocks.OrderByDescending(s => s.Score!.CompositeScore)];
        }

        var dtos = stocks
            .Select((stock, index) => MapToDto(index + 1, stock))
            .ToList()
            .AsReadOnly();

        if (screenCache is not null && dtos.Count > 0)
        {
            await screenCache.SetAsync(cacheKey, dtos, CacheDuration, cancellationToken);
        }

        return Result<IReadOnlyList<StockResultDto>>.Success(dtos);
    }

    private static string BuildCacheKey(RunScreenQuery query)
    {
        var normalizedQuery = string.Join(
            ' ',
            query.Query.Split([' ', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries));
        var w = query.Weights ?? ScoringWeights.Default;
        var fetchLimit = GetFetchLimit(query);
        var rawKey = $"{query.Strategy}|{normalizedQuery}|max={fetchLimit}|enrich={query.EnrichTopStocks}|topN={query.TopNToEnrich}|w={w.Growth}:{w.Profitability}:{w.Valuation}:{w.BalanceSheet}:{w.CashFlow}:{w.Governance}";
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawKey));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    private static int GetFetchLimit(RunScreenQuery query) =>
        query.Strategy == StrategyType.Nifty50
            ? Math.Max(query.MaxStocks, 1000)
            : query.MaxStocks;

    private async Task<IReadOnlySet<string>> ResolveNifty50SymbolsAsync(CancellationToken cancellationToken)
    {
        if (nseClient is not null)
        {
            try
            {
                var constituents = await nseClient.GetNifty50ConstituentsAsync(cancellationToken);
                if (constituents.Count > 0)
                {
                    return constituents
                        .Select(c => c.Symbol)
                        .ToHashSet(StringComparer.OrdinalIgnoreCase);
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch
            {
                // Fall back to bundled Nifty 50 list when NSE fetch fails.
            }
        }

        return Nifty50Constituents.Symbols;
    }

    private static StockResultDto MapToDto(int rank, StockAnalysis stock)
    {
        var s = stock.Score!;
        var m = stock.Metrics;
        return new StockResultDto(
            Rank: rank,
            Symbol: stock.Symbol,
            Name: stock.Name,
            CompanyUrl: stock.CompanyUrl,
            CompositeScore: s.CompositeScore,
            Grade: s.Grade.ToDisplayString(),
            GrowthScore: s.GrowthScore,
            ProfitabilityScore: s.ProfitabilityScore,
            ValuationScore: s.ValuationScore,
            BalanceSheetScore: s.BalanceSheetScore,
            CashFlowScore: s.CashFlowScore,
            GovernanceScore: s.GovernanceScore,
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
            CfoToPat5Yr: m.CfoToPat5Yr,
            PromoterHoldingPct: m.PromoterHoldingPct,
            PledgedPct: m.PledgedPct,
            LatestQuarterPatCr: m.LatestQuarterPatCr,
            IsEnriched: stock.IsEnriched,
            Pros: stock.Pros,
            Cons: stock.Cons,
            About: stock.About,
            Sector: stock.Sector);
    }
}
