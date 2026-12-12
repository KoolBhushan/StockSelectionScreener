// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Domain.Enums;
using FundamentalScreener.Domain.ValueObjects;

namespace FundamentalScreener.Application.Features.Technicals;

public sealed record TechnicalResultDto(
    string Symbol,
    string Name,
    decimal? FundamentalScore,
    string? FundamentalGrade,
    IReadOnlyList<OhlcvBar> Bars,
    TechnicalIndicators Indicators,
    IReadOnlyList<TechnicalStrategyEvaluation> Evaluations,
    bool FromCache)
{
    public string StageDisplay => Indicators.Stage.ToDisplayString();

    public string BestSignalSummary
    {
        get
        {
            var buys = Evaluations.Where(e => e.Action == TradeAction.Buy).Select(e => e.Name).ToList();
            if (buys.Count > 0)
                return $"BUY ({buys.Count}): {buys[0]}";

            var watches = Evaluations.Where(e => e.Action == TradeAction.Watch).Select(e => e.Name).ToList();
            if (watches.Count > 0)
                return $"WATCH ({watches.Count}): {watches[0]}";

            var sells = Evaluations.Where(e => e.Action == TradeAction.Sell).ToList();
            return sells.Count > 0 ? "SELL / AVOID (Weak Trend)" : "HOLD / WAIT";
        }
    }

    public TechnicalStrategyEvaluation? GetEvaluation(TechnicalStrategyType strategyType) =>
        Evaluations.FirstOrDefault(e => e.StrategyType == strategyType);
}
