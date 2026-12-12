// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Domain.Enums;
using FundamentalScreener.Domain.ValueObjects;

namespace FundamentalScreener.Domain.Services;

/// <summary>
/// Pure domain service that scores a company across six fundamental dimensions (0-100).
/// </summary>
public sealed class FundamentalScoringService
{
    public ScoreBreakdown Score(FundamentalMetrics m, ScoringWeights? weights = null)
    {
        ArgumentNullException.ThrowIfNull(m);
        weights ??= ScoringWeights.Default;

        var growth = ScoreGrowth(m);
        var profitability = ScoreProfitability(m);
        var valuation = ScoreValuation(m);
        var balanceSheet = ScoreBalanceSheet(m);
        var cashFlow = ScoreCashFlow(m);
        var governance = ScoreGovernance(m);

        var weightedSum =
            (growth * weights.Growth) +
            (profitability * weights.Profitability) +
            (valuation * weights.Valuation) +
            (balanceSheet * weights.BalanceSheet) +
            (cashFlow * weights.CashFlow) +
            (governance * weights.Governance);

        var composite = Math.Round(weightedSum / weights.TotalWeight, 1, MidpointRounding.AwayFromZero);
        var grade = AssignGrade(composite);

        return new ScoreBreakdown(
            growth,
            profitability,
            valuation,
            balanceSheet,
            cashFlow,
            governance,
            composite,
            grade);
    }

    private static decimal ScoreGrowth(FundamentalMetrics m)
    {
        var scores = new List<decimal>();

        if (m.SalesGrowth5YrPct is { } sales)
        {
            scores.Add(sales switch
            {
                >= 25m => 100m,
                >= 15m => 75m,
                >= 10m => 50m,
                >= 5m => 25m,
                _ => 10m
            });
        }

        if (m.ProfitGrowth5YrPct is { } profit)
        {
            scores.Add(profit switch
            {
                >= 30m => 100m,
                >= 20m => 80m,
                >= 12m => 55m,
                >= 5m => 30m,
                _ => 10m
            });
        }

        if (m.SalesGrowth5YrPct is > 0m and var s && m.ProfitGrowth5YrPct is { } p)
        {
            if (p > s * 1.2m)
                scores.Add(90m);
            else if (p >= s)
                scores.Add(60m);
            else
                scores.Add(30m);
        }

        return AverageOrDefault(scores);
    }

    private static decimal ScoreProfitability(FundamentalMetrics m)
    {
        var scores = new List<decimal>();

        if (m.ReturnOnEquityPct is { } roe)
        {
            scores.Add(roe switch
            {
                >= 25m => 100m,
                >= 20m => 85m,
                >= 15m => 65m,
                >= 10m => 40m,
                _ => 15m
            });
        }

        if (m.ReturnOnCapitalEmployedPct is { } roce)
        {
            scores.Add(roce switch
            {
                >= 30m => 100m,
                >= 20m => 80m,
                >= 15m => 60m,
                >= 10m => 35m,
                _ => 10m
            });
        }

        if (m.OperatingProfitMarginPct is { } opm)
        {
            scores.Add(opm switch
            {
                >= 25m => 100m,
                >= 18m => 75m,
                >= 12m => 50m,
                >= 5m => 25m,
                _ => 5m
            });
        }

        if (m.NetProfitMarginPct is { } npm)
        {
            scores.Add(npm switch
            {
                >= 20m => 100m,
                >= 12m => 70m,
                >= 7m => 45m,
                >= 3m => 20m,
                _ => 5m
            });
        }

        return AverageOrDefault(scores);
    }

    private static decimal ScoreValuation(FundamentalMetrics m)
    {
        var scores = new List<decimal>();

        if (m.PriceToEarnings is { } pe)
        {
            scores.Add(pe switch
            {
                <= 0m => 0m,
                <= 10m => 100m,
                <= 15m => 85m,
                <= 20m => 70m,
                <= 25m => 55m,
                <= 35m => 35m,
                <= 50m => 15m,
                _ => 5m
            });
        }

        if (m.PriceToBook is { } pb)
        {
            scores.Add(pb switch
            {
                <= 1m => 100m,
                <= 2m => 80m,
                <= 3m => 60m,
                <= 5m => 40m,
                <= 8m => 20m,
                _ => 5m
            });
        }

        if (m.DividendYieldPct is { } div)
        {
            scores.Add(div switch
            {
                >= 4m => 100m,
                >= 2.5m => 80m,
                >= 1.5m => 60m,
                >= 0.5m => 35m,
                _ => 15m
            });
        }

        if (m.PegRatio is { } peg)
        {
            scores.Add(peg switch
            {
                > 0m and <= 0.5m => 100m,
                <= 1.0m => 80m,
                <= 1.5m => 55m,
                <= 2.0m => 30m,
                _ => 10m
            });
        }

        if (m.PriceToEarnings is > 0m and var peVal && m.ReturnOnEquityPct is > 0m and var roeVal)
        {
            var ratio = peVal / roeVal;
            scores.Add(ratio switch
            {
                <= 1.0m => 90m,
                <= 1.5m => 65m,
                <= 2.5m => 40m,
                _ => 15m
            });
        }

        return AverageOrDefault(scores);
    }

    private static decimal ScoreBalanceSheet(FundamentalMetrics m)
    {
        var scores = new List<decimal>();

        if (m.DebtToEquity is { } de)
        {
            scores.Add(de switch
            {
                <= 0m => 100m,
                <= 0.1m => 95m,
                <= 0.3m => 85m,
                <= 0.5m => 70m,
                <= 1.0m => 45m,
                <= 1.5m => 25m,
                _ => 5m
            });
        }
        else if (m.DebtCr is { } debt && m.AssetsCr is > 0m and var assets)
        {
            var debtToAssets = debt / assets;
            if (debt <= 0m) scores.Add(100m);
            else if (debtToAssets <= 0.05m) scores.Add(95m);
            else if (debtToAssets <= 0.15m) scores.Add(80m);
            else if (debtToAssets <= 0.30m) scores.Add(60m);
            else scores.Add(30m);
        }

        if (m.CurrentRatio is { } cr)
        {
            scores.Add(cr switch
            {
                >= 2.5m => 90m,
                >= 2.0m => 80m,
                >= 1.5m => 70m,
                >= 1.2m => 55m,
                >= 1.0m => 35m,
                _ => 10m
            });
        }

        if (m.InterestCoverage is { } icr)
        {
            scores.Add(icr switch
            {
                >= 10m => 100m,
                >= 5m => 80m,
                >= 3m => 60m,
                >= 1.5m => 30m,
                _ => 5m
            });
        }

        return AverageOrDefault(scores);
    }

    private static decimal ScoreCashFlow(FundamentalMetrics m)
    {
        if (m.CfoToPat5Yr is not { } cfoPat)
            return 50m;

        return cfoPat switch
        {
            >= 1.1m => 100m,
            >= 0.9m => 85m,
            >= 0.7m => 65m,
            >= 0.4m => 35m,
            _ => 10m
        };
    }

    private static decimal ScoreGovernance(FundamentalMetrics m)
    {
        var scores = new List<decimal>();

        if (m.PromoterHoldingPct is { } promoter)
        {
            scores.Add(promoter switch
            {
                >= 65m => 90m,
                >= 50m => 80m,
                >= 40m => 65m,
                >= 30m => 45m,
                >= 20m => 30m,
                _ => 15m
            });
        }

        if (m.PledgedPct is { } pledge)
        {
            scores.Add(pledge switch
            {
                <= 0m => 100m,
                <= 5m => 80m,
                <= 10m => 55m,
                <= 20m => 30m,
                <= 40m => 15m,
                _ => 0m
            });
        }

        return AverageOrDefault(scores);
    }

    private static StockGrade AssignGrade(decimal score) => score switch
    {
        >= 85m => StockGrade.APlus,
        >= 75m => StockGrade.A,
        >= 65m => StockGrade.BPlus,
        >= 55m => StockGrade.B,
        >= 45m => StockGrade.CPlus,
        >= 35m => StockGrade.C,
        _ => StockGrade.D
    };

    private static decimal AverageOrDefault(List<decimal> scores) =>
        scores.Count == 0
            ? 50m
            : Math.Round(scores.Average(), 1, MidpointRounding.AwayFromZero);
}
