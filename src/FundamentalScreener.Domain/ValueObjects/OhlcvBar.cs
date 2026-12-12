// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

namespace FundamentalScreener.Domain.ValueObjects;

/// <summary>
/// Single daily OHLCV candlestick bar.
/// </summary>
public sealed record OhlcvBar(
    DateOnly Date,
    decimal Open,
    decimal High,
    decimal Low,
    decimal Close,
    long Volume);
