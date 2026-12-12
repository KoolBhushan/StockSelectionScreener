// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Domain.Enums;

namespace FundamentalScreener.Domain.ValueObjects;

/// <summary>
/// Computed technical indicator snapshot and aligned historical series for charting.
/// </summary>
public sealed record TechnicalIndicators
{
    public decimal LatestPrice { get; init; }
    public decimal? Ema20 { get; init; }
    public decimal? Sma50 { get; init; }
    public decimal? Sma200 { get; init; }
    public decimal? Sma200SlopePct { get; init; }
    public decimal? Rsi14 { get; init; }
    public decimal? MacdLine { get; init; }
    public decimal? MacdSignal { get; init; }
    public decimal? MacdHistogram { get; init; }
    public decimal? Atr14 { get; init; }
    public decimal? BollingerUpper { get; init; }
    public decimal? BollingerLower { get; init; }
    public decimal? BollingerBandwidthPct { get; init; }
    public bool IsBollingerSqueeze { get; init; }
    public decimal? VolumeRatio { get; init; }
    public decimal? High52Week { get; init; }
    public decimal? Low52Week { get; init; }
    public decimal? DistFrom52WHighPct { get; init; }
    public decimal? DistFrom20EmaPct { get; init; }
    public decimal? DistFrom50SmaPct { get; init; }
    public decimal? DistFrom200SmaPct { get; init; }
    public MarketStage Stage { get; init; }

    // Supporting flags for strategy rules
    public decimal? Recent5DaySwingLow { get; init; }
    public decimal? Prior20DayHigh { get; init; }
    public bool IsLatestCandleBullish { get; init; }
    public bool WasBelowSma200InLast60Days { get; init; }
    public bool MacdTurnedPositiveRecently { get; init; }
    public bool WasRsiOversoldInLast5Days { get; init; }

    // 120-day Fibonacci Retracement levels
    public decimal? SwingHigh120 { get; init; }
    public decimal? SwingLow120 { get; init; }
    public decimal? Fib382 { get; init; }
    public decimal? Fib500 { get; init; }
    public decimal? Fib618 { get; init; }
    public bool IsBullishImpulse120 { get; init; }

    // Aligned series (same length as Bars) for chart overlays
    public IReadOnlyList<decimal?> Ema20Series { get; init; } = [];
    public IReadOnlyList<decimal?> Sma50Series { get; init; } = [];
    public IReadOnlyList<decimal?> Sma200Series { get; init; } = [];
    public IReadOnlyList<decimal?> BollingerUpperSeries { get; init; } = [];
    public IReadOnlyList<decimal?> BollingerLowerSeries { get; init; } = [];
    public IReadOnlyList<decimal?> VolumeMa20Series { get; init; } = [];
    public IReadOnlyList<decimal?> Rsi14Series { get; init; } = [];
    public IReadOnlyList<decimal?> MacdLineSeries { get; init; } = [];
    public IReadOnlyList<decimal?> MacdSignalSeries { get; init; } = [];
    public IReadOnlyList<decimal?> MacdHistogramSeries { get; init; } = [];
}
