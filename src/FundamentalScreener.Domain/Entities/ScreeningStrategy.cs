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
            StrategyType.Nifty50,
            Nifty50Constituents.WatchlistName,
            "All 50 Nifty 50 benchmark constituents scored and ranked by fundamentals",
            "Market Capitalization > 25000"),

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
            "Market Capitalization > 1000 AND Sales growth 5Years > 10 AND Profit growth 5Years > 12 AND Return on equity > 15 AND Return on capital employed > 15 AND Debt to equity < 0.5 AND Promoter holding > 40 AND Pledged percentage < 10 AND Price to Earning < 30 AND Current ratio > 1.2"),

        new(
            StrategyType.Garp,
            "GARP (Growth at Reasonable Price)",
            "5Y compounding, multi-year ROCE consistency, positive free cash flow, and PEG < 1.5",
            "Market Capitalization > 1000 AND Sales growth 5Years > 15 AND Profit growth 5Years > 18 AND Average return on capital employed 5Years > 18 AND Return on capital employed > 18 AND PEG Ratio > 0 AND PEG Ratio < 1.5 AND Debt to equity < 0.4 AND Interest Coverage Ratio > 5 AND Promoter holding > 45 AND Pledged percentage < 2 AND Free cash flow 5years > 0"),

        new(
            StrategyType.CoffeeCan,
            "Coffee Can Compounders",
            "10-year revenue and profit consistency with durable ROCE and near-zero debt",
            "Market Capitalization > 3000 AND Sales growth 10Years > 10 AND Profit growth 10Years > 12 AND Average return on capital employed 10Years > 15 AND Return on capital employed > 18 AND Debt to equity < 0.2 AND Promoter holding > 50 AND Pledged percentage = 0 AND Free cash flow 5years > 0 AND Price to Earning < 55"),

        new(
            StrategyType.EarningsAcceleration,
            "Earnings Acceleration",
            "Strong recent quarterly sales and profit momentum backed by high ROCE and healthy OPM",
            "Market Capitalization > 1000 AND YOY Quarterly sales growth > 15 AND YOY Quarterly profit growth > 25 AND Profit growth 3Years > 15 AND Return on capital employed > 18 AND OPM > 12 AND Debt to equity < 0.5 AND Promoter holding > 45 AND Pledged percentage < 5 AND Cash from operations last year > 0 AND Price to Earning < 40"),

        new(
            StrategyType.DebtFreeCash,
            "Debt-Free Cash Machines",
            "Capital-light businesses with minimal debt, zero pledge, and strong free cash generation",
            "Market Capitalization > 1500 AND Debt to equity < 0.1 AND Free cash flow 5years > 0 AND Cash from operations last year > 0 AND Return on capital employed > 22 AND Return on equity > 18 AND Sales growth 5Years > 10 AND Profit growth 5Years > 12 AND Promoter holding > 50 AND Pledged percentage = 0 AND Price to Earning < 45"),

        new(
            StrategyType.AntiTrapValue,
            "Anti-Trap Value",
            "Reasonably valued stocks with EV/EBITDA discipline, growing quarterly profits, and positive CFO",
            "Market Capitalization > 1000 AND Price to Earning < 18 AND EVEBITDA < 11 AND YOY Quarterly profit growth > 12 AND Return on capital employed > 15 AND Average return on capital employed 5Years > 14 AND Debt to equity < 0.5 AND Cash from operations last year > 0 AND Promoter holding > 45 AND Pledged percentage < 5"),

        new(
            StrategyType.EmergingLeaders,
            "Emerging Leaders",
            "Fast-growing mid and small caps with clean balance sheets and strong promoter holding",
            "Market Capitalization > 500 AND Market Capitalization < 15000 AND Sales growth 5Years > 18 AND Profit growth 5Years > 22 AND YOY Quarterly profit growth > 15 AND Return on capital employed > 20 AND Debt to equity < 0.35 AND Interest Coverage Ratio > 5 AND Promoter holding > 50 AND Pledged percentage = 0 AND Free cash flow 3years > 0 AND PEG Ratio > 0 AND PEG Ratio < 1.5")
    ];
}
