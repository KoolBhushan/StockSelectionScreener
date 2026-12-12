// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

namespace FundamentalScreener.Application.Abstractions;

public sealed record WatchlistItem(
    string Symbol,
    string Name,
    decimal? FundamentalScore,
    string? Grade,
    DateTimeOffset AddedAtUtc);

/// <summary>
/// Port for persisting the user's curated stock watchlist.
/// </summary>
public interface IWatchlistStore
{
    Task<IReadOnlyList<WatchlistItem>> GetAllAsync(CancellationToken cancellationToken);

    Task SaveAllAsync(IReadOnlyList<WatchlistItem> items, CancellationToken cancellationToken);
}
