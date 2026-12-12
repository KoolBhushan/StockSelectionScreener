// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

namespace FundamentalScreener.Domain.Enums;

public enum TradeAction
{
    Buy,
    Watch,
    Hold,
    Sell
}

public static class TradeActionExtensions
{
    public static string ToDisplayString(this TradeAction action) => action switch
    {
        TradeAction.Buy => "BUY",
        TradeAction.Watch => "WATCH (NEAR)",
        TradeAction.Hold => "HOLD / WAIT",
        TradeAction.Sell => "SELL / AVOID",
        _ => action.ToString().ToUpperInvariant()
    };
}
