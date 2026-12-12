// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

namespace FundamentalScreener.Domain.Enums;

public enum MarketStage
{
    InsufficientData,
    Stage1Basing,
    Stage2Uptrend,
    Stage3Distribution,
    Stage4Downtrend
}

public static class MarketStageExtensions
{
    public static string ToDisplayString(this MarketStage stage) => stage switch
    {
        MarketStage.Stage2Uptrend => "Stage 2 Uptrend",
        MarketStage.Stage1Basing => "Stage 1 Basing",
        MarketStage.Stage3Distribution => "Stage 3 Topping",
        MarketStage.Stage4Downtrend => "Stage 4 Downtrend",
        _ => "Insufficient Data"
    };
}
