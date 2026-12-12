// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Domain.Enums;
using FundamentalScreener.Domain.ValueObjects;

namespace FundamentalScreener.Domain.Services;

/// <summary>
/// Pure domain service computing technical indicators and aligned chart series from daily OHLCV bars.
/// </summary>
public sealed class TechnicalIndicatorService
{
    public TechnicalIndicators Compute(IReadOnlyList<OhlcvBar> bars)
    {
        ArgumentNullException.ThrowIfNull(bars);
        if (bars.Count == 0)
            throw new ArgumentException("At least one OHLCV bar is required.", nameof(bars));

        var ordered = bars.OrderBy(b => b.Date).ToList();
        var n = ordered.Count;
        var closes = ordered.Select(b => b.Close).ToArray();
        var volumes = ordered.Select(b => (decimal)b.Volume).ToArray();

        var ema20 = CalculateEma(closes, 20);
        var sma50 = CalculateSma(closes, 50);
        var sma200 = CalculateSma(closes, 200);
        var rsi14 = CalculateWilderRsi(closes, 14);
        var atr14 = CalculateWilderAtr(ordered, 14);
        var (macdLine, macdSignal, macdHist) = CalculateMacd(closes);
        var (bbUpper, bbLower, bbBandwidth) = CalculateBollinger(closes, 20, 2m);
        var volMa20 = CalculateSma(volumes, 20);

        var last = n - 1;
        var latestBar = ordered[last];
        var price = latestBar.Close;

        var latestEma20 = ema20[last];
        var latestSma50 = sma50[last];
        var latestSma200 = sma200[last];

        decimal? sma200SlopePct = null;
        if (last >= 20 && latestSma200.HasValue && sma200[last - 20] is > 0m and var prevSma200)
        {
            sma200SlopePct = Round2(((latestSma200.Value - prevSma200) / prevSma200) * 100m);
        }

        decimal? volumeRatio = null;
        if (volMa20[last] is > 0m and var avgVol)
        {
            volumeRatio = Round2(latestBar.Volume / avgVol);
        }

        // 52-week (~252 trading days) high / low
        var lookback252Start = Math.Max(0, n - 252);
        var slice252 = ordered.Skip(lookback252Start).ToList();
        var high52W = slice252.Max(b => b.High);
        var low52W = slice252.Min(b => b.Low);
        var distFrom52WHigh = high52W > 0m ? Round2(((price - high52W) / high52W) * 100m) : (decimal?)null;

        // Bollinger squeeze: current bandwidth in lowest 20% of last 120 bars
        var isSqueeze = false;
        var latestBbBw = bbBandwidth[last];
        if (latestBbBw.HasValue)
        {
            var bwWindow = bbBandwidth
                .Skip(Math.Max(0, n - 120))
                .Where(v => v.HasValue)
                .Select(v => v!.Value)
                .OrderBy(v => v)
                .ToList();

            if (bwWindow.Count >= 20)
            {
                var p20Index = Math.Max(0, (int)(bwWindow.Count * 0.20) - 1);
                isSqueeze = latestBbBw.Value <= bwWindow[p20Index];
            }
        }

        // Recent 5-day swing low & prior 20-day high (excluding today)
        var recent5Low = ordered.Skip(Math.Max(0, n - 5)).Min(b => b.Low);
        decimal? prior20High = n >= 2
            ? ordered.Skip(Math.Max(0, n - 21)).Take(Math.Min(20, n - 1)).Max(b => b.High)
            : null;

        var isBullishCandle = latestBar.Close > latestBar.Open ||
                              (n >= 2 && latestBar.Close > ordered[last - 1].High);

        // Was below 200 SMA in last 60 days (excluding today)?
        var wasBelow200 = false;
        var start60 = Math.Max(0, n - 61);
        for (var i = start60; i < last; i++)
        {
            if (sma200[i].HasValue && ordered[i].Close < sma200[i]!.Value)
            {
                wasBelow200 = true;
                break;
            }
        }

        // Did MACD histogram turn positive within last 3 days or MACD > Signal?
        var macdTurnedPos = false;
        if (macdHist[last] is > 0m)
        {
            for (var i = Math.Max(0, last - 3); i < last; i++)
            {
                if (macdHist[i] is <= 0m)
                {
                    macdTurnedPos = true;
                    break;
                }
            }
        }

        // Was RSI(14) <= 38 in the last 5 trading days?
        var wasRsiOversold = false;
        for (var i = Math.Max(0, n - 5); i <= last; i++)
        {
            if (rsi14[i] is <= 38m)
            {
                wasRsiOversold = true;
                break;
            }
        }

        // 120-day Fibonacci retracement (Swing Low -> Swing High)
        var slice120Start = Math.Max(0, n - 120);
        decimal? swingHigh120 = null;
        decimal? swingLow120 = null;
        decimal? fib382 = null;
        decimal? fib500 = null;
        decimal? fib618 = null;
        var isBullishImpulse = false;

        if (n - slice120Start >= 20)
        {
            var highIdx = slice120Start;
            var lowIdx = slice120Start;
            for (var i = slice120Start + 1; i < n; i++)
            {
                if (ordered[i].High > ordered[highIdx].High) highIdx = i;
                if (ordered[i].Low < ordered[lowIdx].Low) lowIdx = i;
            }

            swingHigh120 = Round2(ordered[highIdx].High);
            swingLow120 = Round2(ordered[lowIdx].Low);
            isBullishImpulse = lowIdx < highIdx && swingHigh120 > swingLow120;

            var range120 = swingHigh120.Value - swingLow120.Value;
            if (range120 > 0m)
            {
                fib382 = Round2(swingHigh120.Value - (0.382m * range120));
                fib500 = Round2(swingHigh120.Value - (0.500m * range120));
                fib618 = Round2(swingHigh120.Value - (0.618m * range120));
            }
        }

        var stage = DetermineStage(price, latestSma50, latestSma200, sma200SlopePct);

        return new TechnicalIndicators
        {
            LatestPrice = Round2(price),
            Ema20 = RoundNullable(latestEma20),
            Sma50 = RoundNullable(latestSma50),
            Sma200 = RoundNullable(latestSma200),
            Sma200SlopePct = sma200SlopePct,
            Rsi14 = RoundNullable(rsi14[last]),
            MacdLine = RoundNullable(macdLine[last]),
            MacdSignal = RoundNullable(macdSignal[last]),
            MacdHistogram = RoundNullable(macdHist[last]),
            Atr14 = RoundNullable(atr14[last]),
            BollingerUpper = RoundNullable(bbUpper[last]),
            BollingerLower = RoundNullable(bbLower[last]),
            BollingerBandwidthPct = RoundNullable(latestBbBw),
            IsBollingerSqueeze = isSqueeze,
            VolumeRatio = volumeRatio,
            High52Week = Round2(high52W),
            Low52Week = Round2(low52W),
            DistFrom52WHighPct = distFrom52WHigh,
            DistFrom20EmaPct = PercentDiff(price, latestEma20),
            DistFrom50SmaPct = PercentDiff(price, latestSma50),
            DistFrom200SmaPct = PercentDiff(price, latestSma200),
            Stage = stage,
            Recent5DaySwingLow = Round2(recent5Low),
            Prior20DayHigh = prior20High.HasValue ? Round2(prior20High.Value) : null,
            IsLatestCandleBullish = isBullishCandle,
            WasBelowSma200InLast60Days = wasBelow200,
            MacdTurnedPositiveRecently = macdTurnedPos,
            WasRsiOversoldInLast5Days = wasRsiOversold,
            SwingHigh120 = swingHigh120,
            SwingLow120 = swingLow120,
            Fib382 = fib382,
            Fib500 = fib500,
            Fib618 = fib618,
            IsBullishImpulse120 = isBullishImpulse,
            Ema20Series = ema20,
            Sma50Series = sma50,
            Sma200Series = sma200,
            BollingerUpperSeries = bbUpper,
            BollingerLowerSeries = bbLower,
            VolumeMa20Series = volMa20,
            Rsi14Series = rsi14,
            MacdLineSeries = macdLine,
            MacdSignalSeries = macdSignal,
            MacdHistogramSeries = macdHist
        };
    }

    private static MarketStage DetermineStage(
        decimal price,
        decimal? sma50,
        decimal? sma200,
        decimal? sma200Slope)
    {
        if (!sma50.HasValue || !sma200.HasValue)
            return MarketStage.InsufficientData;

        if (price > sma200.Value && sma50.Value > sma200.Value)
            return MarketStage.Stage2Uptrend;

        if (price < sma200.Value && sma50.Value < sma200.Value)
            return MarketStage.Stage4Downtrend;

        if (price >= sma200.Value && (sma200Slope ?? 0m) >= -1m)
            return MarketStage.Stage1Basing;

        return MarketStage.Stage3Distribution;
    }

    private static decimal?[] CalculateSma(decimal[] values, int period)
    {
        var result = new decimal?[values.Length];
        if (values.Length < period)
            return result;

        decimal sum = 0m;
        for (var i = 0; i < values.Length; i++)
        {
            sum += values[i];
            if (i >= period)
                sum -= values[i - period];

            if (i >= period - 1)
                result[i] = sum / period;
        }

        return result;
    }

    private static decimal?[] CalculateEma(decimal[] values, int period)
    {
        var result = new decimal?[values.Length];
        if (values.Length < period)
            return result;

        var multiplier = 2m / (period + 1m);
        decimal seedSum = 0m;
        for (var i = 0; i < period; i++)
            seedSum += values[i];

        var prev = seedSum / period;
        result[period - 1] = prev;

        for (var i = period; i < values.Length; i++)
        {
            prev = ((values[i] - prev) * multiplier) + prev;
            result[i] = prev;
        }

        return result;
    }

    private static decimal?[] CalculateWilderRsi(decimal[] closes, int period)
    {
        var result = new decimal?[closes.Length];
        if (closes.Length <= period)
            return result;

        decimal gainSum = 0m;
        decimal lossSum = 0m;

        for (var i = 1; i <= period; i++)
        {
            var delta = closes[i] - closes[i - 1];
            if (delta > 0m) gainSum += delta;
            else lossSum += -delta;
        }

        var avgGain = gainSum / period;
        var avgLoss = lossSum / period;
        result[period] = ComputeRsiValue(avgGain, avgLoss);

        for (var i = period + 1; i < closes.Length; i++)
        {
            var delta = closes[i] - closes[i - 1];
            var gain = delta > 0m ? delta : 0m;
            var loss = delta < 0m ? -delta : 0m;

            avgGain = ((avgGain * (period - 1)) + gain) / period;
            avgLoss = ((avgLoss * (period - 1)) + loss) / period;
            result[i] = ComputeRsiValue(avgGain, avgLoss);
        }

        return result;
    }

    private static decimal ComputeRsiValue(decimal avgGain, decimal avgLoss)
    {
        if (avgLoss == 0m)
            return avgGain == 0m ? 50m : 100m;

        var rs = avgGain / avgLoss;
        return 100m - (100m / (1m + rs));
    }

    private static decimal?[] CalculateWilderAtr(List<OhlcvBar> bars, int period)
    {
        var result = new decimal?[bars.Count];
        if (bars.Count <= period)
            return result;

        var tr = new decimal[bars.Count];
        tr[0] = bars[0].High - bars[0].Low;
        for (var i = 1; i < bars.Count; i++)
        {
            var hl = bars[i].High - bars[i].Low;
            var hc = Math.Abs(bars[i].High - bars[i - 1].Close);
            var lc = Math.Abs(bars[i].Low - bars[i - 1].Close);
            tr[i] = Math.Max(hl, Math.Max(hc, lc));
        }

        decimal seed = 0m;
        for (var i = 1; i <= period; i++)
            seed += tr[i];

        var atr = seed / period;
        result[period] = atr;

        for (var i = period + 1; i < bars.Count; i++)
        {
            atr = ((atr * (period - 1)) + tr[i]) / period;
            result[i] = atr;
        }

        return result;
    }

    private static (decimal?[] Line, decimal?[] Signal, decimal?[] Hist) CalculateMacd(decimal[] closes)
    {
        var ema12 = CalculateEma(closes, 12);
        var ema26 = CalculateEma(closes, 26);

        var line = new decimal?[closes.Length];
        var validMacd = new List<decimal>();
        var validIndices = new List<int>();

        for (var i = 0; i < closes.Length; i++)
        {
            if (ema12[i].HasValue && ema26[i].HasValue)
            {
                var m = ema12[i]!.Value - ema26[i]!.Value;
                line[i] = m;
                validMacd.Add(m);
                validIndices.Add(i);
            }
        }

        var signal = new decimal?[closes.Length];
        var hist = new decimal?[closes.Length];

        if (validMacd.Count >= 9)
        {
            var sigEma = CalculateEma([.. validMacd], 9);
            for (var j = 0; j < sigEma.Length; j++)
            {
                if (sigEma[j].HasValue)
                {
                    var origIdx = validIndices[j];
                    signal[origIdx] = sigEma[j];
                    hist[origIdx] = line[origIdx]!.Value - sigEma[j]!.Value;
                }
            }
        }

        return (line, signal, hist);
    }

    private static (decimal?[] Upper, decimal?[] Lower, decimal?[] BandwidthPct) CalculateBollinger(
        decimal[] closes,
        int period,
        decimal stdDevFactor)
    {
        var middle = CalculateSma(closes, period);
        var upper = new decimal?[closes.Length];
        var lower = new decimal?[closes.Length];
        var bandwidth = new decimal?[closes.Length];

        for (var i = period - 1; i < closes.Length; i++)
        {
            var avg = middle[i]!.Value;
            decimal sumSq = 0m;
            for (var j = i - period + 1; j <= i; j++)
            {
                var diff = closes[j] - avg;
                sumSq += diff * diff;
            }

            var stdDev = (decimal)Math.Sqrt((double)(sumSq / period));
            var u = avg + (stdDevFactor * stdDev);
            var l = avg - (stdDevFactor * stdDev);

            upper[i] = u;
            lower[i] = l;
            if (avg > 0m)
                bandwidth[i] = ((u - l) / avg) * 100m;
        }

        return (upper, lower, bandwidth);
    }

    private static decimal? PercentDiff(decimal price, decimal? baseline) =>
        baseline is > 0m and var b ? Round2(((price - b) / b) * 100m) : null;

    private static decimal Round2(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    private static decimal? RoundNullable(decimal? value) =>
        value.HasValue ? Round2(value.Value) : null;
}
