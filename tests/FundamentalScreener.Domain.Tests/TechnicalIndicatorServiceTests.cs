// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Domain.Enums;
using FundamentalScreener.Domain.Services;
using FundamentalScreener.Domain.ValueObjects;
using Xunit;

namespace FundamentalScreener.Domain.Tests;

public sealed class TechnicalIndicatorServiceTests
{
    private readonly TechnicalIndicatorService _sut = new();

    [Fact]
    public void Compute_SteadyUptrend250Bars_DetectsStage2AndValidIndicators()
    {
        var bars = GenerateBars(250, i => 100m + (i * 0.5m), volume: 100_000);

        var ind = _sut.Compute(bars);

        Assert.Equal(MarketStage.Stage2Uptrend, ind.Stage);
        Assert.NotNull(ind.Ema20);
        Assert.NotNull(ind.Sma50);
        Assert.NotNull(ind.Sma200);
        Assert.True(ind.LatestPrice > ind.Ema20);
        Assert.True(ind.Ema20 > ind.Sma50);
        Assert.True(ind.Sma50 > ind.Sma200);
        Assert.True(ind.Sma200SlopePct > 0m);
        Assert.NotNull(ind.Atr14);
        Assert.True(ind.Atr14 > 0m);
        Assert.Equal(250, ind.Ema20Series.Count);
        Assert.Equal(250, ind.Rsi14Series.Count);
    }

    [Fact]
    public void Compute_ShortSeriesUnder200Bars_ReturnsInsufficientDataForStageWithoutThrowing()
    {
        var bars = GenerateBars(60, i => 200m + i, volume: 50_000);

        var ind = _sut.Compute(bars);

        Assert.Equal(MarketStage.InsufficientData, ind.Stage);
        Assert.NotNull(ind.Ema20);
        Assert.NotNull(ind.Sma50);
        Assert.Null(ind.Sma200);
        Assert.NotNull(ind.Rsi14);
    }

    private static List<OhlcvBar> GenerateBars(int count, Func<int, decimal> closeSelector, long volume)
    {
        var start = new DateOnly(2025, 1, 1);
        var list = new List<OhlcvBar>(count);
        for (var i = 0; i < count; i++)
        {
            var c = closeSelector(i);
            list.Add(new OhlcvBar(start.AddDays(i), c - 1m, c + 2m, c - 2m, c, volume));
        }
        return list;
    }
}
