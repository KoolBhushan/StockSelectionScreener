// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Domain.Enums;

namespace FundamentalScreener.Domain.ValueObjects;

public sealed record StrategyRuleCheck(string Description, bool Passed);

public sealed record TechnicalStrategyEvaluation(
    TechnicalStrategyType StrategyType,
    string Name,
    TradingHorizon Horizon,
    SignalStatus Status,
    TradeAction Action,
    string ActionReason,
    IReadOnlyList<StrategyRuleCheck> Rules,
    decimal? SuggestedStopLoss,
    decimal? Target2R,
    decimal? Target3R,
    string EntryNote,
    string ExitNote)
{
    public int PassedCount => Rules.Count(r => r.Passed);
    public int TotalCount => Rules.Count;
    public string ActionDisplay => Action.ToDisplayString();
}
