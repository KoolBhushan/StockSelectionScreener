// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Domain.Enums;
using FundamentalScreener.Domain.ValueObjects;

namespace FundamentalScreener.Application.Features.Screening;

public sealed record RunScreenQuery(
    string Query,
    string? Username,
    string? Password,
    bool EnrichTopStocks = false,
    int TopNToEnrich = 15,
    int MaxStocks = 50,
    ScoringWeights? Weights = null,
    bool BypassCache = false,
    StrategyType Strategy = StrategyType.Custom);
