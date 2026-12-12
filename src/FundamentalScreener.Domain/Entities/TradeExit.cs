// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Domain.Enums;

namespace FundamentalScreener.Domain.Entities;

/// <summary>
/// Represents a single partial or full exit execution against a <see cref="TradeEntry"/>.
/// </summary>
public sealed record TradeExit(
    Guid Id,
    Guid TradeId,
    DateTimeOffset ExitDateUtc,
    decimal ExitPrice,
    int Quantity,
    ExitReason Reason,
    decimal Charges = 0m,
    string? Notes = null);
