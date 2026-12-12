// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Domain.Enums;
using FundamentalScreener.Domain.ValueObjects;

namespace FundamentalScreener.Domain.Services;

/// <summary>
/// Evaluates all nine readymade Swing, Short-Term, and Long-Term technical strategies with Buy/Sell guidance.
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
            EvaluateSwingFibonacciGoldenZone(ind),
            EvaluateSwingRsiOversoldBounce(ind),
            EvaluateShortTermStage2Trend(ind),
            EvaluateShortTermSma50MacdBounce(ind),
            EvaluateShortTermGoldenCrossMomentum(ind),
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
            ind,
            stop,
            "BUY on bullish reversal candle off 20 EMA with above-average volume.",
            "SELL 50% at 2R; exit remaining on daily close below 20 EMA.");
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
            ind,
            stop,
            "BUY on decisive close above 20-day high with >= 1.5x volume; avoid chasing > 5%.",
            "SELL partial at 2R-3R; exit remainder on daily close below 20 EMA.");
    }

    private static TechnicalStrategyEvaluation EvaluateSwingFibonacciGoldenZone(TechnicalIndicators ind)
    {
        var inGoldenZone = ind.Fib382.HasValue && ind.Fib618.HasValue &&
                           ind.LatestPrice >= ind.Fib618.Value * 0.985m &&
                           ind.LatestPrice <= ind.Fib382.Value * 1.015m;

        var rules = new List<StrategyRuleCheck>
        {
            new("Bullish 120-day impulse & Price > 200 SMA",
                ind.IsBullishImpulse120 && ind.Sma200.HasValue && ind.LatestPrice > ind.Sma200),
            new($"Price in Fibonacci 38.2%-61.8% Golden Zone ({FormatFibRange(ind)})",
                inGoldenZone),
            new("RSI(14) holding support (38 to 56)",
                ind.Rsi14 is >= 38m and <= 56m),
            new("Bullish reversal candle off Fib level",
                ind.IsLatestCandleBullish)
        };

        var fibStop = ind.Fib618.HasValue ? Math.Round(ind.Fib618.Value * 0.97m, 2) : (decimal?)null;
        var stop = ComputeStopLoss(ind, 1.5m, fibStop);
        return BuildEvaluation(
            TechnicalStrategyType.SwingFibonacciGoldenZone,
            "Swing: Fibonacci Golden Zone (38.2%-61.8%)",
            TradingHorizon.Swing,
            rules,
            ind,
            stop,
            "BUY on bounce from 50%-61.8% Fib retracement; scale in above prior day's high.",
            "SELL immediately if price closes decisively below 61.8% Fib support; book gains near prior Swing High.");
    }

    private static TechnicalStrategyEvaluation EvaluateSwingRsiOversoldBounce(TechnicalIndicators ind)
    {
        var nearLowerSupport = (ind.BollingerLower.HasValue && ind.LatestPrice <= ind.BollingerLower.Value * 1.03m) ||
                               (ind.DistFrom50SmaPct is >= -3m and <= 2m) ||
                               (ind.DistFrom200SmaPct is >= -2m and <= 3m);

        var rules = new List<StrategyRuleCheck>
        {
            new("Primary uptrend intact (Price > 200 SMA)",
                ind.Sma200.HasValue && ind.LatestPrice > ind.Sma200),
            new("RSI(14) dipped oversold (<= 38 in last 5d or <= 40 now)",
                ind.WasRsiOversoldInLast5Days || ind.Rsi14 is <= 40m),
            new("Near Lower Bollinger Band or 50/200 SMA support",
                nearLowerSupport),
            new("Latest candle turning bullish",
                ind.IsLatestCandleBullish)
        };

        var stop = ComputeStopLoss(ind, 1.5m, ind.Recent5DaySwingLow);
        return BuildEvaluation(
            TechnicalStrategyType.SwingRsiOversoldBounce,
            "Swing: RSI Oversold Mean-Reversion",
            TradingHorizon.Swing,
            rules,
            ind,
            stop,
            "BUY on bullish reversal candle after RSI cools below 38-40 inside an uptrend.",
            "SELL when RSI(14) reaches 62-68 or price hits 20 EMA / Upper Bollinger Band.");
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
            ind,
            stop,
            "BUY 50% on tight consolidation or pullback; add 50% on higher low.",
            "SELL on 2 consecutive closes below 50 SMA on above-average volume.");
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
            ind,
            stop,
            "BUY as price bounces off 50 SMA and MACD histogram turns upward.",
            "SELL 33% if > 25% above 50 SMA or RSI > 75; exit full on 50 SMA breakdown.");
    }

    private static TechnicalStrategyEvaluation EvaluateShortTermGoldenCrossMomentum(TechnicalIndicators ind)
    {
        var rules = new List<StrategyRuleCheck>
        {
            new("Golden Cross alignment (50 SMA > 200 SMA)",
                ind.Sma50.HasValue && ind.Sma200.HasValue && ind.Sma50 > ind.Sma200),
            new("Momentum stack (Price > 20 EMA > 50 SMA)",
                ind.Ema20.HasValue && ind.Sma50.HasValue && ind.LatestPrice > ind.Ema20 && ind.Ema20 > ind.Sma50),
            new("MACD > Signal and Histogram > 0",
                ind.MacdLine.HasValue && ind.MacdSignal.HasValue && ind.MacdLine > ind.MacdSignal && ind.MacdHistogram > 0m),
            new("RSI(14) strong without exhaustion (55 to 74)",
                ind.Rsi14 is >= 55m and <= 74m)
        };

        var stop = ComputeStopLoss(ind, 1.5m, ind.Ema20);
        return BuildEvaluation(
            TechnicalStrategyType.ShortTermGoldenCrossMomentum,
            "Short-Term: Golden Cross & Momentum",
            TradingHorizon.ShortTerm,
            rules,
            ind,
            stop,
            "BUY / Ride trend while Price > 20 EMA > 50 SMA > 200 SMA and MACD > Signal.",
            "SELL on daily close below 20 EMA or bearish MACD signal crossover.");
    }

    private static TechnicalStrategyEvaluation EvaluateLongTermQualityStage2(
        TechnicalIndicators ind,
        decimal? fundamentalScore)
    {
        var faLabel = fundamentalScore.HasValue
            ? $"Fundamental Composite Score >= 65 (Current: {fundamentalScore.Value:F1})"
            : "Fundamental Composite Score >= 65 (Add from Screener)";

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
            ind,
            stop,
            "BUY in 2-3 tranches when a Grade B+/A/A+ compounder sits in Stage 2.",
            "SELL only on 200 SMA breakdown or fundamental thesis break.");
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
            ind,
            stop,
            "BUY 50% on decisive close above 200 SMA; add 50% after higher-low hold.",
            "SELL if price fails back below 200 SMA on high volume.");
    }

    private static string FormatFibRange(TechnicalIndicators ind) =>
        ind.Fib618.HasValue && ind.Fib382.HasValue
            ? $"₹{ind.Fib618.Value:N0}-₹{ind.Fib382.Value:N0}"
            : "NA";

    private static decimal? ComputeStopLoss(TechnicalIndicators ind, decimal atrMultiplier, decimal? structuralLevel)
    {
        decimal? atrStop = ind.Atr14.HasValue
            ? Math.Round(ind.LatestPrice - (ind.Atr14.Value * atrMultiplier), 2)
            : null;

        if (atrStop.HasValue && structuralLevel.HasValue && structuralLevel.Value < ind.LatestPrice)
            return Math.Max(atrStop.Value, structuralLevel.Value);

        return atrStop ?? structuralLevel;
    }

    private static TechnicalStrategyEvaluation BuildEvaluation(
        TechnicalStrategyType type,
        string name,
        TradingHorizon horizon,
        List<StrategyRuleCheck> rules,
        TechnicalIndicators ind,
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

        var (action, reason) = DetermineTradeAction(status, ind);

        decimal? target2R = null;
        decimal? target3R = null;
        if (stopLoss.HasValue && stopLoss.Value < ind.LatestPrice)
        {
            var risk = ind.LatestPrice - stopLoss.Value;
            target2R = Math.Round(ind.LatestPrice + (2m * risk), 2);
            target3R = Math.Round(ind.LatestPrice + (3m * risk), 2);
        }

        return new TechnicalStrategyEvaluation(
            type,
            name,
            horizon,
            status,
            action,
            reason,
            rules.AsReadOnly(),
            stopLoss,
            target2R,
            target3R,
            entryNote,
            exitNote);
    }

    private static (TradeAction Action, string Reason) DetermineTradeAction(SignalStatus status, TechnicalIndicators ind)
    {
        if (status == SignalStatus.Pass)
            return (TradeAction.Buy, "All strategy entry rules are met.");

        if (ind.Stage is MarketStage.Stage4Downtrend or MarketStage.Stage3Distribution ||
            (ind.Sma200.HasValue && ind.LatestPrice < ind.Sma200.Value))
        {
            return (TradeAction.Sell, "Below 200 SMA / weak trend stage — avoid new longs or tighten exit.");
        }

        if (ind.Rsi14 is > 75m)
            return (TradeAction.Sell, "Overheated (RSI > 75) — consider booking partial profits, wait for pullback.");

        if (status == SignalStatus.Near)
            return (TradeAction.Watch, "Only 1 rule away — keep on radar for entry trigger.");

        return (TradeAction.Hold, "Setup not triggered yet — wait for rules to align.");
    }
}
