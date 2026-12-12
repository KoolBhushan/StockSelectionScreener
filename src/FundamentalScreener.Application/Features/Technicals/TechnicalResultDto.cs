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
            var passing = Evaluations.Where(e => e.Status == SignalStatus.Pass).Select(e => e.Name).ToList();
            if (passing.Count > 0)
                return $"PASS ({passing.Count}): {passing[0]}";

            var near = Evaluations.Where(e => e.Status == SignalStatus.Near).Select(e => e.Name).ToList();
            return near.Count > 0 ? $"NEAR: {near[0]}" : "No Active Signal";
        }
    }

    public TechnicalStrategyEvaluation? GetEvaluation(TechnicalStrategyType strategyType) =>
        Evaluations.FirstOrDefault(e => e.StrategyType == strategyType);
}
