// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Application.Abstractions;
using FundamentalScreener.Application.Features.Screening;
using FundamentalScreener.Domain.Entities;
using FundamentalScreener.Domain.Services;
using FundamentalScreener.Domain.ValueObjects;
using Xunit;

namespace FundamentalScreener.Application.Tests;

public sealed class RunScreenHandlerTests
{
    [Fact]
    public async Task HandleAsync_EmptyQuery_ReturnsValidationFailure()
    {
        var handler = new RunScreenHandler(new FakeScreenerDataSource([]), new FundamentalScoringService());

        var result = await handler.HandleAsync(new RunScreenQuery("  ", null, null));

        Assert.False(result.IsSuccess);
        Assert.Equal("Screen.QueryRequired", result.Errors[0].Code);
    }

    [Fact]
    public async Task HandleAsync_WithEnrichment_PreservesAllStocksAndReRanks()
    {
        var s1 = new StockAnalysis("AAA", "Alpha Ltd", "https://www.screener.in/company/AAA/", new FundamentalMetrics
        {
            SalesGrowth5YrPct = 20m,
            ProfitGrowth5YrPct = 25m,
            ReturnOnCapitalEmployedPct = 30m,
            PriceToEarnings = 15m
        });

        var s2 = new StockAnalysis("BBB", "Beta Ltd", "https://www.screener.in/company/BBB/", new FundamentalMetrics
        {
            SalesGrowth5YrPct = 20m,
            ProfitGrowth5YrPct = 25m,
            ReturnOnCapitalEmployedPct = 30m,
            PriceToEarnings = 14m
        });

        var enrichment = new Dictionary<string, CompanyEnrichmentData>
        {
            ["BBB"] = new(0.2m, 30m, 25m, -10m, [], ["Low cash conversion"]),
            ["AAA"] = new(1.2m, 70m, 0m, 100m, ["Debt free"], [])
        };

        var handler = new RunScreenHandler(
            new FakeScreenerDataSource([s1, s2], enrichment),
            new FundamentalScoringService());

        var result = await handler.HandleAsync(new RunScreenQuery(
            "Market Capitalization > 5000",
            Username: null,
            Password: null,
            EnrichTopStocks: true,
            TopNToEnrich: 2,
            MaxStocks: 50));

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value!.Count);
        Assert.Equal("AAA", result.Value[0].Symbol);
        Assert.Equal(1.2m, result.Value[0].CfoToPat5Yr);
        Assert.True(result.Value[0].CompositeScore > result.Value[1].CompositeScore);
    }

    private sealed class FakeScreenerDataSource(
        IReadOnlyList<StockAnalysis> stocks,
        IReadOnlyDictionary<string, CompanyEnrichmentData>? enrichments = null) : IScreenerDataSource
    {
        public Task<bool> LoginAsync(string username, string password, CancellationToken cancellationToken) =>
            Task.FromResult(true);

        public Task<IReadOnlyList<StockAnalysis>> RunScreenAsync(
            string query,
            int maxStocks,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<StockAnalysis>>(stocks.Take(maxStocks).ToList());

        public Task<CompanyEnrichmentData?> GetCompanyEnrichmentAsync(
            string symbol,
            CancellationToken cancellationToken)
        {
            if (enrichments is not null && enrichments.TryGetValue(symbol, out var data))
                return Task.FromResult<CompanyEnrichmentData?>(data);

            return Task.FromResult<CompanyEnrichmentData?>(null);
        }
    }
}
