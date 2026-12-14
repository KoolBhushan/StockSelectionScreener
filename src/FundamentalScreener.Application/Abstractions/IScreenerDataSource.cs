// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Domain.Entities;
using FundamentalScreener.Domain.ValueObjects;

namespace FundamentalScreener.Application.Abstractions;

public sealed record CompanyEnrichmentData(
    decimal? CfoToPat5Yr,
    decimal? PromoterHoldingPct,
    decimal? PledgedPct,
    decimal? LatestQuarterPatCr,
    IReadOnlyList<string> Pros,
    IReadOnlyList<string> Cons,
    string? About = null,
    string? Sector = null,
    FundamentalMetrics? Metrics = null,
    decimal? SectorPe = null);

/// <summary>
/// Port for fetching fundamental stock screening data from an external provider.
/// </summary>
public interface IScreenerDataSource
{
    Task<bool> LoginAsync(
        string username,
        string password,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<StockAnalysis>> RunScreenAsync(
        string query,
        int maxStocks,
        CancellationToken cancellationToken);

    Task<CompanyEnrichmentData?> GetCompanyEnrichmentAsync(
        string symbol,
        CancellationToken cancellationToken);

    Task<decimal?> GetSectorPeAsync(string symbol, CancellationToken cancellationToken) =>
        Task.FromResult<decimal?>(null);
}
