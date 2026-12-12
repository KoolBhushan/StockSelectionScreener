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
/// Default watchlist naming helpers.
/// </summary>
public static class WatchlistDefaults
{
    public const string DefaultWatchlistName = "Quality Compounder";

    public static string Normalize(string? watchlistName) =>
        string.IsNullOrWhiteSpace(watchlistName) ? DefaultWatchlistName : watchlistName.Trim();
}

/// <summary>
/// Port for persisting the user's curated per-strategy stock watchlists.
/// </summary>
public interface IWatchlistStore
{
    Task<IReadOnlyList<WatchlistItem>> GetAllAsync(string watchlistName, CancellationToken cancellationToken);

    Task SaveAllAsync(string watchlistName, IReadOnlyList<WatchlistItem> items, CancellationToken cancellationToken);

    Task<IReadOnlyList<string>> GetWatchlistNamesAsync(CancellationToken cancellationToken);
}
