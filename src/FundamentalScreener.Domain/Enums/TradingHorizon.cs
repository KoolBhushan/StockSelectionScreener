// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

namespace FundamentalScreener.Domain.Enums;

public enum TradingHorizon
{
    Swing,
    ShortTerm,
    LongTerm
}

public static class TradingHorizonExtensions
{
    public static string ToDisplayString(this TradingHorizon horizon) => horizon switch
    {
        TradingHorizon.Swing => "Swing (3-15 Days)",
        TradingHorizon.ShortTerm => "Short-Term (3W-3M)",
        TradingHorizon.LongTerm => "Long-Term (3M+)",
        _ => horizon.ToString()
    };
}
