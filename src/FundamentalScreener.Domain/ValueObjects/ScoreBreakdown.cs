// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Domain.Enums;

namespace FundamentalScreener.Domain.ValueObjects;

/// <summary>
/// Computed 0-100 fundamental score breakdown and resulting grade.
/// </summary>
public sealed record ScoreBreakdown(
    decimal GrowthScore,
    decimal ProfitabilityScore,
    decimal ValuationScore,
    decimal BalanceSheetScore,
    decimal CashFlowScore,
    decimal GovernanceScore,
    decimal CompositeScore,
    StockGrade Grade);
