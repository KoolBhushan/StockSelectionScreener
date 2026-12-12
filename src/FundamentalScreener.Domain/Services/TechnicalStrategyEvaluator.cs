// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Domain.Enums;
using FundamentalScreener.Domain.ValueObjects;

namespace FundamentalScreener.Domain.Services;

/// <summary>
/// Evaluates all six readymade Swing, Short-Term, and Long-Term technical strategies for a stock.
/// </summary>
public sealed class TechnicalStrategyEvaluator
{
    public IReadOnlyList<TechnicalStrategyEvaluation> EvaluateAll(
        TechnicalIndicators ind,
        decimal? fundamentalScore = null)
    {
        ArgumentNullException.ThrowIfNull(ind);

        return
        [
            EvaluateSwingEmaPullback(ind),
            EvaluateSwingVolatilitySqueeze(ind),
            EvaluateShortTermStage2Trend(ind),
            EvaluateShortTermSma50MacdBounce(ind),
            EvaluateLongTermQualityStage2(ind, fundamentalScore),
            EvaluateLongTermSma200Reclaim(ind)
        ];
    }

    private static TechnicalStrategyEvaluation EvaluateSwingEmaPullback(TechnicalIndicators ind)
    {
        var rules = new List<StrategyRuleCheck>
        {
            new("Uptrend structure (Price > 50 SMA > 200 SMA)",
                ind.Sma50.HasValue && ind.Sma200.HasValue && ind.LatestPrice > ind.Sma50 && ind.Sma50 > ind.Sma200),
            new("Pullback near 20 EMA (-2% to +3%)",
                ind.DistFrom20EmaPct is >= -2m and <= 3m),
            new("RSI(14) in pullback support zone (40 to 58)",
                ind.Rsi14 is >= 40m and <= 58m),
            new("Latest candle shows bullish turn",
                ind.IsLatestCandleBullish)
        };

        var stop = ComputeStopLoss(ind, 1.5m, ind.Recent5DaySwingLow);
        return BuildEvaluation(
            TechnicalStrategyType.SwingEmaPullback,
            "Swing: 20-EMA Pullback",
            TradingHorizon.Swing,
            rules,
            ind.LatestPrice,
            stop,
            "Enter on bullish reversal candle off 20 EMA with above-average volume.",
            "Book 50% at 2R; trail remainder on daily close below 20 EMA.");
    }

    private static TechnicalStrategyEvaluation EvaluateSwingVolatilitySqueeze(TechnicalIndicators ind)
    {
        var breakoutAbove20High = ind.Prior20DayHigh.HasValue && ind.LatestPrice > ind.Prior20DayHigh.Value;
        var notChased = !ind.Prior20DayHigh.HasValue || ind.LatestPrice <= ind.Prior20DayHigh.Value * 1.05m;

        var rules = new List<StrategyRuleCheck>
        {
            new("Long-term uptrend (Price > 200 SMA)",
                ind.Sma200.HasValue && ind.LatestPrice > ind.Sma200),
            new("Tight volatility squeeze (BB Bandwidth bottom 20%)",
                ind.IsBollingerSqueeze),
            new("Breakout above prior 20-day high (< 5% extended)",
                breakoutAbove20High && notChased),
            new("Volume expansion (>= 1.5x 20-day average)",
                ind.VolumeRatio is >= 1.5m)
        };

        var stop = ComputeStopLoss(ind, 1.5m, null);
        return BuildEvaluation(
            TechnicalStrategyType.SwingVolatilitySqueeze,
            "Swing: Volatility Squeeze Breakout",
            TradingHorizon.Swing,
            rules,
            ind.LatestPrice,
            stop,
            "Enter on decisive close above 20-day high with >= 1.5x volume; do not chase > 5%.",
            "Book partial profits at 2R-3R; trail remainder below 20 EMA.");
    }

    private static TechnicalStrategyEvaluation EvaluateShortTermStage2Trend(TechnicalIndicators ind)
    {
        var rules = new List<StrategyRuleCheck>
        {
            new("Stage 2 alignment (Price > 50 SMA > 200 SMA)",
                ind.Stage == MarketStage.Stage2Uptrend),
            new("200 SMA flat or sloping up (>= 0%)",
                ind.Sma200SlopePct is >= 0m),
            new("Within 25% of 52-Week High",
                ind.DistFrom52WHighPct is >= -25m),
            new("Healthy momentum (RSI 50 to 72)",
                ind.Rsi14 is >= 50m and <= 72m),
            new("Not overextended (<= 15% above 50 SMA)",
                ind.DistFrom50SmaPct is >= 0m and <= 15m)
        };

        var sma50Stop = ind.Sma50.HasValue ? Math.Round(ind.Sma50.Value * 0.98m, 2) : (decimal?)null;
        var stop = ComputeStopLoss(ind, 2.0m, sma50Stop);
        return BuildEvaluation(
            TechnicalStrategyType.ShortTermStage2Trend,
            "Short-Term: Stage 2 Trend Template",
            TradingHorizon.ShortTerm,
            rules,
            ind.LatestPrice,
            stop,
            "Enter 50% on tight consolidation or pullback; add 50% on higher low.",
            "Trail below 50 SMA (exit on 2 consecutive closes below 50 SMA).");
    }

    private static TechnicalStrategyEvaluation EvaluateShortTermSma50MacdBounce(TechnicalIndicators ind)
    {
        var macdBullish = (ind.MacdLine.HasValue && ind.MacdSignal.HasValue && ind.MacdLine > ind.MacdSignal) ||
                          ind.MacdTurnedPositiveRecently;

        var rules = new List<StrategyRuleCheck>
        {
            new("Above long-term trend (Price > 200 SMA)",
                ind.Sma200.HasValue && ind.LatestPrice > ind.Sma200),
            new("Testing 50 SMA support (-2% to +3.5%)",
                ind.DistFrom50SmaPct is >= -2m and <= 3.5m),
            new("MACD bullish crossover or turning positive",
                macdBullish),
            new("RSI(14) in recovery zone (42 to 62)",
                ind.Rsi14 is >= 42m and <= 62m)
        };

        var sma50Stop = ind.Sma50.HasValue ? Math.Round(ind.Sma50.Value * 0.97m, 2) : (decimal?)null;
        var stop = ComputeStopLoss(ind, 1.5m, sma50Stop);
        return BuildEvaluation(
            TechnicalStrategyType.ShortTermSma50MacdBounce,
            "Short-Term: 50-SMA Bounce + MACD",
            TradingHorizon.ShortTerm,
            rules,
            ind.LatestPrice,
            stop,
            "Enter as price bounces off 50 SMA and MACD histogram turns upward.",
            "Book 33% if > 25% above 50 SMA or RSI > 75; trail below 50 SMA.");
    }

    private static TechnicalStrategyEvaluation EvaluateLongTermQualityStage2(
        TechnicalIndicators ind,
        decimal? fundamentalScore)
    {
        var faLabel = fundamentalScore.HasValue
            ? $"Fundamental Composite Score >= 65 (Current: {fundamentalScore.Value:F1})"
            : "Fundamental Composite Score >= 65 (Run Screener or add from Screener)";

        var rules = new List<StrategyRuleCheck>
        {
            new(faLabel, fundamentalScore is >= 65m),
            new("Stage 2 Uptrend (Price > 50 SMA > 200 SMA)",
                ind.Stage == MarketStage.Stage2Uptrend),
            new("Reasonable entry zone (-5% to +15% vs 50 SMA)",
                ind.DistFrom50SmaPct is >= -5m and <= 15m),
            new("Not overheated (RSI <= 72)",
                ind.Rsi14 is <= 72m)
        };

        var sma200Stop = ind.Sma200.HasValue ? Math.Round(ind.Sma200.Value * 0.97m, 2) : (decimal?)null;
        var stop = ComputeStopLoss(ind, 2.0m, sma200Stop);
        return BuildEvaluation(
            TechnicalStrategyType.LongTermQualityStage2,
            "Long-Term: Quality + Stage 2 Hybrid",
            TradingHorizon.LongTerm,
            rules,
            ind.LatestPrice,
            stop,
            "Accumulate in 2-3 tranches when a Grade B+/A/A+ compounder sits in Stage 2.",
            "Hold while Price > 200 SMA and fundamentals stay intact; trim on extreme P/E.");
    }

    private static TechnicalStrategyEvaluation EvaluateLongTermSma200Reclaim(TechnicalIndicators ind)
    {
        var rules = new List<StrategyRuleCheck>
        {
            new("Price reclaimed above 200 SMA (0% to +6%)",
                ind.DistFrom200SmaPct is >= 0m and <= 6m),
            new("Previously below 200 SMA within last 60 days",
                ind.WasBelowSma200InLast60Days),
            new("Momentum turning bullish (RSI >= 50)",
                ind.Rsi14 is >= 50m),
            new("Volume confirmation (>= 1.2x average)",
                ind.VolumeRatio is >= 1.2m)
        };

        var sma200Stop = ind.Sma200.HasValue ? Math.Round(ind.Sma200.Value * 0.97m, 2) : (decimal?)null;
        var stop = ComputeStopLoss(ind, 2.0m, sma200Stop);
        return BuildEvaluation(
            TechnicalStrategyType.LongTermSma200Reclaim,
            "Long-Term: 200-SMA Reclaim",
            TradingHorizon.LongTerm,
            rules,
            ind.LatestPrice,
            stop,
            "Enter 50% on decisive close above 200 SMA; add 50% after higher-low hold.",
            "Exit if price fails back below 200 SMA on high volume.");
    }

    private static decimal? ComputeStopLoss(TechnicalIndicators ind, decimal atrMultiplier, decimal? structuralLevel)
    {
        decimal? atrStop = ind.Atr14.HasValue
            ? Math.Round(ind.LatestPrice - (ind.Atr14.Value * atrMultiplier), 2)
            : null;

        if (atrStop.HasValue && structuralLevel.HasValue && structuralLevel.Value < ind.LatestPrice)
        {
            // Choose the tighter valid stop below current price
            return Math.Max(atrStop.Value, structuralLevel.Value);
        }

        return atrStop ?? structuralLevel;
    }

    private static TechnicalStrategyEvaluation BuildEvaluation(
        TechnicalStrategyType type,
        string name,
        TradingHorizon horizon,
        List<StrategyRuleCheck> rules,
        decimal price,
        decimal? stopLoss,
        string entryNote,
        string exitNote)
    {
        var passed = rules.Count(r => r.Passed);
        var status = passed == rules.Count
            ? SignalStatus.Pass
            : passed >= rules.Count - 1
                ? SignalStatus.Near
                : SignalStatus.Fail;

        decimal? target2R = null;
        decimal? target3R = null;
        if (stopLoss.HasValue && stopLoss.Value < price)
        {
            var risk = price - stopLoss.Value;
            target2R = Math.Round(price + (2m * risk), 2);
            target3R = Math.Round(price + (3m * risk), 2);
        }

        return new TechnicalStrategyEvaluation(
            type,
            name,
            horizon,
            status,
            rules.AsReadOnly(),
            stopLoss,
            target2R,
            target3R,
            entryNote,
            exitNote);
    }
}
