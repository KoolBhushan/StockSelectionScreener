// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Domain.Enums;

namespace FundamentalScreener.Domain.Entities;

/// <summary>
/// Represents a logged swing/positional trade linked to a fundamental strategy watchlist
/// and a technical entry strategy.
/// </summary>
public sealed record TradeEntry(
    Guid Id,
    string Symbol,
    string CompanyName,
    string WatchlistName,
    TechnicalStrategyType TechnicalStrategy,
    DateTimeOffset EntryDateUtc,
    decimal EntryPrice,
    int Quantity,
    decimal InitialStopLoss,
    decimal CurrentStopLoss,
    decimal? Target2R,
    decimal? Target3R,
    decimal? FundamentalScoreAtEntry,
    string? GradeAtEntry,
    string? EntryNotes,
    TradeStatus Status,
    IReadOnlyList<TradeExit> Exits);
