// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Domain.ValueObjects;

namespace FundamentalScreener.Application.Abstractions;

/// <summary>
/// Port for fetching historical daily OHLCV bars from Yahoo Finance.
/// </summary>
public interface IYahooFinanceClient
{
    Task<IReadOnlyList<OhlcvBar>> GetHistoricalBarsAsync(
        string symbol,
        string range,
        CancellationToken cancellationToken);
}
