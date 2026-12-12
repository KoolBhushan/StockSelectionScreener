// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Domain.Enums;
using FundamentalScreener.Domain.Services;
using FundamentalScreener.Domain.ValueObjects;
using Xunit;

namespace FundamentalScreener.Domain.Tests;

public sealed class TechnicalStrategyEvaluatorTests
{
    private readonly TechnicalStrategyEvaluator _sut = new();

    [Fact]
    public void EvaluateAll_ReturnsAllSixStrategiesWithStopAndTargets()
    {
        var ind = new TechnicalIndicators
        {
            LatestPrice = 1000m,
            Ema20 = 990m,
            Sma50 = 950m,
            Sma200 = 850m,
            Sma200SlopePct = 2.5m,
            Rsi14 = 52m,
            Atr14 = 20m,
            MacdLine = 12m,
            MacdSignal = 8m,
            VolumeRatio = 1.6m,
            DistFrom52WHighPct = -5m,
            DistFrom20EmaPct = 1.0m,
            DistFrom50SmaPct = 5.3m,
            DistFrom200SmaPct = 17.6m,
            Stage = MarketStage.Stage2Uptrend,
            Recent5DaySwingLow = 975m,
            IsLatestCandleBullish = true
        };

        var evals = _sut.EvaluateAll(ind, fundamentalScore: 80m);

        Assert.Equal(9, evals.Count);

        var pullback = evals.Single(e => e.StrategyType == TechnicalStrategyType.SwingEmaPullback);
        Assert.Equal(SignalStatus.Pass, pullback.Status);
        Assert.Equal(TradeAction.Buy, pullback.Action);
        Assert.NotNull(pullback.SuggestedStopLoss);
        Assert.True(pullback.SuggestedStopLoss < ind.LatestPrice);
        Assert.True(pullback.Target2R > ind.LatestPrice);
        Assert.True(pullback.Target3R > pullback.Target2R);

        var ltQuality = evals.Single(e => e.StrategyType == TechnicalStrategyType.LongTermQualityStage2);
        Assert.Equal(SignalStatus.Pass, ltQuality.Status);
        Assert.Equal(TradeAction.Buy, ltQuality.Action);

        var stage2 = evals.Single(e => e.StrategyType == TechnicalStrategyType.ShortTermStage2Trend);
        Assert.Equal(SignalStatus.Pass, stage2.Status);
    }

    [Fact]
    public void EvaluateAll_FibonacciGoldenZone_ReturnsBuyWhenInRetracementZone()
    {
        var ind = new TechnicalIndicators
        {
            LatestPrice = 950m,
            Sma200 = 850m,
            Rsi14 = 48m,
            Atr14 = 18m,
            Fib382 = 970m,
            Fib500 = 950m,
            Fib618 = 930m,
            IsBullishImpulse120 = true,
            IsLatestCandleBullish = true,
            Stage = MarketStage.Stage2Uptrend
        };

        var evals = _sut.EvaluateAll(ind);
        var fib = evals.Single(e => e.StrategyType == TechnicalStrategyType.SwingFibonacciGoldenZone);

        Assert.Equal(SignalStatus.Pass, fib.Status);
        Assert.Equal(TradeAction.Buy, fib.Action);
    }

    [Fact]
    public void EvaluateAll_Sma200Reclaim_PassesWhenFreshlyAboveSma200WithVolume()
    {
        var ind = new TechnicalIndicators
        {
            LatestPrice = 520m,
            Sma50 = 490m,
            Sma200 = 505m,
            Rsi14 = 56m,
            Atr14 = 12m,
            VolumeRatio = 1.4m,
            DistFrom200SmaPct = 2.97m,
            WasBelowSma200InLast60Days = true,
            Stage = MarketStage.Stage1Basing
        };

        var evals = _sut.EvaluateAll(ind);
        var reclaim = evals.Single(e => e.StrategyType == TechnicalStrategyType.LongTermSma200Reclaim);

        Assert.Equal(SignalStatus.Pass, reclaim.Status);
    }
}
