// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Domain.Enums;
using FundamentalScreener.Domain.Services;
using FundamentalScreener.Domain.ValueObjects;
using Xunit;

namespace FundamentalScreener.Domain.Tests;

public sealed class FundamentalScoringServiceTests
{
    private readonly FundamentalScoringService _sut = new();

    [Fact]
    public void Score_HighQualityCompounder_ReturnsAPlusGrade()
    {
        var metrics = new FundamentalMetrics
        {
            SalesGrowth5YrPct = 25m,
            ProfitGrowth5YrPct = 32m,
            ReturnOnEquityPct = 28m,
            ReturnOnCapitalEmployedPct = 34m,
            PriceToEarnings = 14m,
            PriceToBook = 1.8m,
            DividendYieldPct = 2.6m,
            DebtToEquity = 0.05m,
            CurrentRatio = 2.2m,
            CfoToPat5Yr = 1.25m,
            PromoterHoldingPct = 68m,
            PledgedPct = 0m
        };

        var result = _sut.Score(metrics);

        Assert.True(result.CompositeScore >= 85m);
        Assert.Equal(StockGrade.APlus, result.Grade);
        Assert.Equal(100m, result.CashFlowScore);
    }

    [Fact]
    public void Score_WeakCashFlowAndHighPledge_PenalizesCompositeScore()
    {
        var metrics = new FundamentalMetrics
        {
            SalesGrowth5YrPct = 10m,
            ProfitGrowth5YrPct = 10m,
            ReturnOnCapitalEmployedPct = 15m,
            PriceToEarnings = 35m,
            DebtToEquity = 1.2m,
            CfoToPat5Yr = 0.2m,
            PromoterHoldingPct = 25m,
            PledgedPct = 45m
        };

        var result = _sut.Score(metrics);

        Assert.Equal(10m, result.CashFlowScore);
        Assert.True(result.GovernanceScore < 20m);
        Assert.True(result.CompositeScore < 50m);
    }

    [Fact]
    public void Score_DebtAndAssetsFallback_ComputesBalanceSheetScoreWhenDebtToEquityMissing()
    {
        var metrics = new FundamentalMetrics
        {
            DebtCr = 0m,
            AssetsCr = 5000m
        };

        var result = _sut.Score(metrics);

        Assert.Equal(100m, result.BalanceSheetScore);
    }
}
