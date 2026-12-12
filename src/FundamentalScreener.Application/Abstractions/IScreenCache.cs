// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Application.Features.Screening;

namespace FundamentalScreener.Application.Abstractions;

/// <summary>
/// Port for caching fundamental screening results keyed by formula/query.
/// </summary>
public interface IScreenCache
{
    Task<IReadOnlyList<StockResultDto>?> GetAsync(string cacheKey, CancellationToken cancellationToken);

    Task SetAsync(
        string cacheKey,
        IReadOnlyList<StockResultDto> results,
        TimeSpan ttl,
        CancellationToken cancellationToken);
}
