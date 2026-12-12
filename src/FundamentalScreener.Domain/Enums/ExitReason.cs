// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

namespace FundamentalScreener.Domain.Enums;

/// <summary>
/// Categorizes why an exit leg was executed.
/// </summary>
public enum ExitReason
{
    Target2R,
    Target3R,
    TrailingStop,
    InitialStopLossHit,
    ManualExit,
    FundamentalExit
}
