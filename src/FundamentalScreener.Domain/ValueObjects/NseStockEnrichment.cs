// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

namespace FundamentalScreener.Domain.ValueObjects;

/// <summary>
/// Represents a corporate announcement or news item fetched from NSE India.
/// </summary>
public sealed record NseAnnouncementItem(
    string Subject,
    string Details,
    string PublishedDateText,
    string? AttachmentUrl = null);

/// <summary>
/// Near-live / EOD NSE equity quote, delivery statistics, circuit limits, and recent announcements.
/// </summary>
public sealed record NseStockEnrichment(
    string Symbol,
    decimal? LastPrice,
    decimal? ChangePct,
    decimal? Vwap,
    decimal? DeliveryPct,
    long? DeliveryQuantity,
    long? TradedQuantity,
    decimal? UpperCircuit,
    decimal? LowerCircuit,
    DateTimeOffset FetchedAtUtc,
    IReadOnlyList<NseAnnouncementItem> NewsAndAnnouncements,
    string? Series = null,
    decimal? BandPct = null,
    bool IsDynamicBand = false,
    DateOnly? TradeDate = null,
    decimal? StockPe = null,
    decimal? SectorPe = null,
    decimal? MarketCapCr = null);
