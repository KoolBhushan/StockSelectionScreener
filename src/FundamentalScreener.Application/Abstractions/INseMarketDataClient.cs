// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Domain.ValueObjects;

namespace FundamentalScreener.Application.Abstractions;

/// <summary>
/// Port for fetching NSE EOD delivery %, VWAP, circuit bands, and corporate news.
/// </summary>
public interface INseMarketDataClient
{
    Task<NseStockEnrichment?> GetSnapshotAsync(string symbol, CancellationToken cancellationToken);

    Task<NseStockEnrichment?> GetEquityEnrichmentAsync(string symbol, CancellationToken cancellationToken);

    Task<IReadOnlyList<(string Symbol, string Name)>> GetNifty50ConstituentsAsync(CancellationToken cancellationToken);
}
