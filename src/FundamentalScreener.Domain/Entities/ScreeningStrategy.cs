// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Domain.Enums;

namespace FundamentalScreener.Domain.Entities;

/// <summary>
/// Represents a fundamental screening strategy and its Screener.in query template.
/// </summary>
public sealed record ScreeningStrategy(
    StrategyType Type,
    string Name,
    string Description,
    string DefaultQuery,
    bool IsCustom = false)
{
    public static IReadOnlyList<ScreeningStrategy> Presets { get; } =
    [
        new(
            StrategyType.Quality,
            "Quality Compounder",
            "High-quality businesses with durable competitive advantages and low debt",
            "Market Capitalization > 5000 AND Sales growth 5Years > 10 AND Profit growth 5Years > 12 AND Return on equity > 18 AND Return on capital employed > 18 AND Debt to equity < 0.3 AND Promoter holding > 40 AND Pledged percentage < 5 AND Current ratio > 1.2 AND Price to Earning < 50"),

        new(
            StrategyType.Growth,
            "High Growth",
            "Fast-growing companies with strong earnings momentum",
            "Market Capitalization > 1000 AND Sales growth 5Years > 15 AND Profit growth 5Years > 18 AND Return on equity > 15 AND Return on capital employed > 15 AND Debt to equity < 1 AND Promoter holding > 35 AND Pledged percentage < 15"),

        new(
            StrategyType.Value,
            "Deep Value",
            "Undervalued stocks with solid fundamentals and margin of safety",
            "Market Capitalization > 500 AND Price to Earning < 15 AND Price to book value < 2 AND Return on equity > 12 AND Return on capital employed > 12 AND Dividend yield > 1.5 AND Debt to equity < 0.5 AND Promoter holding > 45 AND Current ratio > 1.5"),

        new(
            StrategyType.Dividend,
            "Dividend Yield",
            "Consistent dividend payers with healthy cash generation",
            "Market Capitalization > 2000 AND Dividend yield > 2 AND Return on equity > 12 AND Debt to equity < 0.5 AND Profit growth 5Years > 5 AND Promoter holding > 40 AND Pledged percentage < 10 AND Current ratio > 1.2"),

        new(
            StrategyType.AllRounder,
            "All-Rounder",
            "Balanced across growth, quality, valuation, and governance",
            "Market Capitalization > 1000 AND Sales growth 5Years > 10 AND Profit growth 5Years > 12 AND Return on equity > 15 AND Return on capital employed > 15 AND Debt to equity < 0.5 AND Promoter holding > 40 AND Pledged percentage < 10 AND Price to Earning < 30 AND Current ratio > 1.2")
    ];
}
