// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Domain.ValueObjects;

namespace FundamentalScreener.Application.Abstractions;

/// <summary>
/// Port for caching historical OHLCV bars with a time-to-live.
/// </summary>
public interface ITechnicalCache
{
    Task<IReadOnlyList<OhlcvBar>?> GetBarsAsync(string cacheKey, CancellationToken cancellationToken);

    Task SetBarsAsync(
        string cacheKey,
        IReadOnlyList<OhlcvBar> bars,
        TimeSpan ttl,
        CancellationToken cancellationToken);
}
