// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

namespace FundamentalScreener.Domain.Enums;

/// <summary>
/// Lifecycle status of a logged trade in the portfolio journal.
/// </summary>
public enum TradeStatus
{
    Open,
    PartiallyClosed,
    Closed,
    StoppedOut
}
