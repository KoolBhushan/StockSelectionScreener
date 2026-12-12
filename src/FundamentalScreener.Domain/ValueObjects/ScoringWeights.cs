// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

namespace FundamentalScreener.Domain.ValueObjects;

/// <summary>
/// Configurable weights for the six fundamental scoring dimensions.
/// </summary>
public sealed record ScoringWeights(
    decimal Growth = 0.20m,
    decimal Profitability = 0.25m,
    decimal Valuation = 0.20m,
    decimal BalanceSheet = 0.15m,
    decimal CashFlow = 0.10m,
    decimal Governance = 0.10m)
{
    public static ScoringWeights Default { get; } = new();

    public decimal TotalWeight
    {
        get
        {
            var total = Growth + Profitability + Valuation + BalanceSheet + CashFlow + Governance;
            return total <= 0m ? 1m : total;
        }
    }
}
