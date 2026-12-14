// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Net;
using System.Text.Json;
using FundamentalScreener.Application.Abstractions;
using FundamentalScreener.Domain.Entities;
using FundamentalScreener.Domain.ValueObjects;
using Microsoft.Extensions.Logging;

namespace FundamentalScreener.Infrastructure.ExternalServices;

/// <summary>
/// Fetches official NSE EOD delivery %, VWAP, and circuit bands from NSE Archives
/// (<c>nsearchives.nseindia.com</c>) and corporate news from <c>www.nseindia.com/api/corporate-announcements</c>.
/// </summary>
public sealed class NseIndiaClient(HttpClient httpClient, ILogger<NseIndiaClient> logger) : INseMarketDataClient
{
    private static readonly TimeSpan BhavdataCacheTtl = TimeSpan.FromHours(6);
    private static readonly TimeSpan SecListCacheTtl = TimeSpan.FromHours(12);
    private static readonly TimeSpan Nifty50CacheTtl = TimeSpan.FromHours(24);
    private static readonly TimeSpan NewsCacheTtl = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan CookieTtl = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan RequestPacing = TimeSpan.FromMilliseconds(850);

    private readonly string _cacheDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "FundamentalScreener",
        "nse_cache");

    private readonly SemaphoreSlim _archivesGate = new(1, 1);
    private readonly SemaphoreSlim _newsGate = new(1, 1);
    private readonly ConcurrentDictionary<string, (DateTimeOffset FetchedUtc, IReadOnlyList<NseAnnouncementItem> Items)> _newsCache = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, (DateTimeOffset FetchedUtc, decimal? LastPrice, decimal? StockPe, decimal? SectorPe, decimal? MarketCapCr)> _quoteCache = new(StringComparer.OrdinalIgnoreCase);

    private Dictionary<string, NseBhavRow>? _bhavMap;
    private DateTimeOffset _bhavLoadedUtc = DateTimeOffset.MinValue;

    private Dictionary<string, NseSecBandRow>? _bandMap;
    private DateTimeOffset _bandLoadedUtc = DateTimeOffset.MinValue;

    private IReadOnlyList<(string Symbol, string Name)>? _nifty50Cache;
    private DateTimeOffset _nifty50LoadedUtc = DateTimeOffset.MinValue;

    private DateTimeOffset _lastCookieWarmupUtc = DateTimeOffset.MinValue;
    private DateTimeOffset _lastNewsRequestUtc = DateTimeOffset.MinValue;

    public async Task<NseStockEnrichment?> GetSnapshotAsync(
        string symbol,
        CancellationToken cancellationToken)
    {
        var sym = symbol.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(sym))
            return null;

        await EnsureArchivesLoadedAsync(cancellationToken);
        return BuildEnrichment(sym, []);
    }

    public async Task<NseStockEnrichment?> GetEquityEnrichmentAsync(
        string symbol,
        CancellationToken cancellationToken)
    {
        var sym = symbol.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(sym))
            return null;

        var archivesTask = EnsureArchivesLoadedAsync(cancellationToken);
        var newsTask = GetAnnouncementsAsync(sym, cancellationToken);
        var quoteTask = GetQuoteFundamentalsAsync(sym, cancellationToken);
        await Task.WhenAll(archivesTask, newsTask, quoteTask);

        return BuildEnrichment(sym, await newsTask, await quoteTask);
    }

    public async Task<IReadOnlyList<(string Symbol, string Name)>> GetNifty50ConstituentsAsync(
        CancellationToken cancellationToken)
    {
        if (_nifty50Cache is { Count: > 0 } && DateTimeOffset.UtcNow - _nifty50LoadedUtc < Nifty50CacheTtl)
            return _nifty50Cache;

        await _archivesGate.WaitAsync(cancellationToken);
        try
        {
            if (_nifty50Cache is { Count: > 0 } && DateTimeOffset.UtcNow - _nifty50LoadedUtc < Nifty50CacheTtl)
                return _nifty50Cache;

            Directory.CreateDirectory(_cacheDir);
            var cacheFile = Path.Combine(_cacheDir, "ind_nifty50list.csv");
            string? csv = null;

            if (File.Exists(cacheFile) && DateTimeOffset.UtcNow - File.GetLastWriteTimeUtc(cacheFile) < Nifty50CacheTtl)
            {
                csv = await File.ReadAllTextAsync(cacheFile, cancellationToken);
            }
            else
            {
                try
                {
                    using var request = new HttpRequestMessage(
                        HttpMethod.Get,
                        "https://nsearchives.nseindia.com/content/indices/ind_nifty50list.csv");
                    request.Headers.TryAddWithoutValidation("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
                    request.Headers.TryAddWithoutValidation("Accept", "text/csv,*/*");

                    using var response = await httpClient.SendAsync(request, cancellationToken);
                    if (response.IsSuccessStatusCode)
                    {
                        csv = await response.Content.ReadAsStringAsync(cancellationToken);
                        if (!string.IsNullOrWhiteSpace(csv))
                            await File.WriteAllTextAsync(cacheFile, csv, cancellationToken);
                    }
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Failed to fetch live Nifty 50 constituent CSV from NSE Archives; falling back to cached/static list.");
                    if (File.Exists(cacheFile))
                        csv = await File.ReadAllTextAsync(cacheFile, cancellationToken);
                }
            }

            var parsed = csv is not null ? NseArchivesParser.ParseNifty50List(csv) : [];
            _nifty50Cache = parsed.Count > 0 ? parsed : Nifty50Constituents.All;
            _nifty50LoadedUtc = DateTimeOffset.UtcNow;
            return _nifty50Cache;
        }
        finally
        {
            _archivesGate.Release();
        }
    }

    private NseStockEnrichment? BuildEnrichment(
        string sym,
        IReadOnlyList<NseAnnouncementItem> news,
        (decimal? LastPrice, decimal? StockPe, decimal? SectorPe, decimal? MarketCapCr) quote = default)
    {
        NseBhavRow? bhav = null;
        _bhavMap?.TryGetValue(sym, out bhav);

        NseSecBandRow? band = null;
        _bandMap?.TryGetValue(sym, out band);

        if (bhav is null && band is null && news.Count == 0 &&
            !quote.LastPrice.HasValue && !quote.StockPe.HasValue && !quote.SectorPe.HasValue && !quote.MarketCapCr.HasValue)
            return null;

        decimal? changePct = null;
        if (bhav is { ClosePrice: > 0m, PrevClose: > 0m })
        {
            changePct = Math.Round(((bhav.ClosePrice.Value - bhav.PrevClose.Value) / bhav.PrevClose.Value) * 100m, 2);
        }

        var (lowerCp, upperCp) = NseArchivesParser.ComputeCircuitLimits(bhav?.ClosePrice ?? quote.LastPrice, band?.BandPct);

        return new NseStockEnrichment(
            Symbol: sym,
            LastPrice: bhav?.ClosePrice ?? quote.LastPrice,
            ChangePct: changePct,
            Vwap: bhav?.AvgPriceVwap,
            DeliveryPct: bhav?.DeliveryPct,
            DeliveryQuantity: bhav?.DeliveryQty,
            TradedQuantity: bhav?.TradedQty,
            UpperCircuit: upperCp,
            LowerCircuit: lowerCp,
            FetchedAtUtc: DateTimeOffset.UtcNow,
            NewsAndAnnouncements: news,
            Series: bhav?.Series ?? band?.Series,
            BandPct: band?.BandPct,
            IsDynamicBand: band?.IsDynamicBand ?? false,
            TradeDate: bhav?.TradeDate,
            StockPe: quote.StockPe,
            SectorPe: quote.SectorPe,
            MarketCapCr: quote.MarketCapCr);
    }

    private async Task EnsureArchivesLoadedAsync(CancellationToken cancellationToken)
    {
        var needBhav = _bhavMap is null || DateTimeOffset.UtcNow - _bhavLoadedUtc >= BhavdataCacheTtl;
        var needBand = _bandMap is null || DateTimeOffset.UtcNow - _bandLoadedUtc >= SecListCacheTtl;
        if (!needBhav && !needBand)
            return;

        await _archivesGate.WaitAsync(cancellationToken);
        try
        {
            Directory.CreateDirectory(_cacheDir);

            if (_bhavMap is null || DateTimeOffset.UtcNow - _bhavLoadedUtc >= BhavdataCacheTtl)
            {
                var bhavCsv = await LoadLatestBhavdataCsvAsync(cancellationToken);
                if (!string.IsNullOrWhiteSpace(bhavCsv))
                {
                    _bhavMap = NseArchivesParser.ParseBhavdata(bhavCsv);
                    _bhavLoadedUtc = DateTimeOffset.UtcNow;
                    logger.LogInformation("Loaded {Count} NSE bhavdata rows", _bhavMap.Count);
                }
            }

            if (_bandMap is null || DateTimeOffset.UtcNow - _bandLoadedUtc >= SecListCacheTtl)
            {
                var secCsv = await LoadSecListCsvAsync(cancellationToken);
                if (!string.IsNullOrWhiteSpace(secCsv))
                {
                    _bandMap = NseArchivesParser.ParseSecList(secCsv);
                    _bandLoadedUtc = DateTimeOffset.UtcNow;
                    logger.LogInformation("Loaded {Count} NSE price-band rows", _bandMap.Count);
                }
            }
        }
        finally
        {
            _archivesGate.Release();
        }
    }

    private async Task<string?> LoadLatestBhavdataCsvAsync(CancellationToken cancellationToken)
    {
        var istToday = DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(5.5)).DateTime);

        for (var offset = 0; offset < 7; offset++)
        {
            var candidate = istToday.AddDays(-offset);
            if (candidate.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
                continue;

            var stamp = candidate.ToString("ddMMyyyy");
            var cachePath = Path.Combine(_cacheDir, $"sec_bhavdata_full_{stamp}.csv");

            if (File.Exists(cachePath) && DateTimeOffset.UtcNow - File.GetLastWriteTimeUtc(cachePath) < BhavdataCacheTtl)
            {
                return await File.ReadAllTextAsync(cachePath, cancellationToken);
            }

            var url = $"https://nsearchives.nseindia.com/products/content/sec_bhavdata_full_{stamp}.csv";
            var csv = await DownloadArchiveCsvAsync(url, cancellationToken);
            if (!string.IsNullOrWhiteSpace(csv))
            {
                await File.WriteAllTextAsync(cachePath, csv, cancellationToken);
                return csv;
            }
        }

        // Fall back to newest cached bhavdata file if offline
        var newest = Directory.GetFiles(_cacheDir, "sec_bhavdata_full_*.csv")
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .FirstOrDefault();

        return newest is not null ? await File.ReadAllTextAsync(newest, cancellationToken) : null;
    }

    private async Task<string?> LoadSecListCsvAsync(CancellationToken cancellationToken)
    {
        var cachePath = Path.Combine(_cacheDir, "sec_list.csv");
        if (File.Exists(cachePath) && DateTimeOffset.UtcNow - File.GetLastWriteTimeUtc(cachePath) < SecListCacheTtl)
        {
            return await File.ReadAllTextAsync(cachePath, cancellationToken);
        }

        const string url = "https://nsearchives.nseindia.com/content/equities/sec_list.csv";
        var csv = await DownloadArchiveCsvAsync(url, cancellationToken);
        if (!string.IsNullOrWhiteSpace(csv))
        {
            await File.WriteAllTextAsync(cachePath, csv, cancellationToken);
            return csv;
        }

        return File.Exists(cachePath) ? await File.ReadAllTextAsync(cachePath, cancellationToken) : null;
    }

    private async Task<string?> DownloadArchiveCsvAsync(string absoluteUrl, CancellationToken cancellationToken)
    {
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, absoluteUrl);
            req.Headers.TryAddWithoutValidation("Accept", "text/csv,*/*");
            using var resp = await httpClient.SendAsync(req, cancellationToken);
            if (!resp.IsSuccessStatusCode)
            {
                logger.LogDebug("NSE archive {Url} returned {StatusCode}", absoluteUrl, (int)resp.StatusCode);
                return null;
            }

            return await resp.Content.ReadAsStringAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed downloading NSE archive {Url}", absoluteUrl);
            return null;
        }
    }

    private async Task<IReadOnlyList<NseAnnouncementItem>> GetAnnouncementsAsync(
        string sym,
        CancellationToken cancellationToken)
    {
        if (_newsCache.TryGetValue(sym, out var cached) &&
            DateTimeOffset.UtcNow - cached.FetchedUtc < NewsCacheTtl)
        {
            return cached.Items;
        }

        var encoded = Uri.EscapeDataString(sym);
        var url = $"/api/corporate-announcements?index=equities&symbol={encoded}";
        var referer = $"https://www.nseindia.com/get-quotes/equity?symbol={encoded}";

        var json = await SendNewsGetAsync(url, referer, cancellationToken);
        if (json is null)
            return [];

        var items = ParseAnnouncements(json);
        _newsCache[sym] = (DateTimeOffset.UtcNow, items);
        return items;
    }

    private async Task<(decimal? LastPrice, decimal? StockPe, decimal? SectorPe, decimal? MarketCapCr)> GetQuoteFundamentalsAsync(
        string sym,
        CancellationToken cancellationToken)
    {
        if (_quoteCache.TryGetValue(sym, out var cached) &&
            DateTimeOffset.UtcNow - cached.FetchedUtc < NewsCacheTtl)
        {
            return (cached.LastPrice, cached.StockPe, cached.SectorPe, cached.MarketCapCr);
        }

        var encoded = Uri.EscapeDataString(sym);
        var url = $"/api/quote-equity?symbol={encoded}";
        var referer = $"https://www.nseindia.com/get-quotes/equity?symbol={encoded}";

        var json = await SendNewsGetAsync(url, referer, cancellationToken);
        if (json is null)
            return default;

        var parsed = ParseQuoteFundamentals(json);
        _quoteCache[sym] = (DateTimeOffset.UtcNow, parsed.LastPrice, parsed.StockPe, parsed.SectorPe, parsed.MarketCapCr);
        return parsed;
    }

    private static (decimal? LastPrice, decimal? StockPe, decimal? SectorPe, decimal? MarketCapCr) ParseQuoteFundamentals(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            decimal? lastPrice = null;
            if (root.TryGetProperty("priceInfo", out var priceInfo))
                lastPrice = ReadDecimal(priceInfo, "lastPrice");

            decimal? stockPe = null;
            decimal? sectorPe = null;
            if (root.TryGetProperty("metadata", out var metadata))
            {
                stockPe = ReadDecimal(metadata, "pdSymbolPe");
                sectorPe = ReadDecimal(metadata, "pdSectorPe");
            }

            decimal? marketCapCr = null;
            if (lastPrice is > 0m &&
                root.TryGetProperty("securityInfo", out var secInfo) &&
                ReadDecimal(secInfo, "issuedSize") is > 0m and var issuedSize)
            {
                marketCapCr = Math.Round((lastPrice.Value * issuedSize) / 10_000_000m, 0);
            }

            return (lastPrice, stockPe, sectorPe, marketCapCr);
        }
        catch
        {
            return default;
        }
    }

    private static decimal? ReadDecimal(JsonElement obj, string propertyName)
    {
        if (!obj.TryGetProperty(propertyName, out var prop))
            return null;

        if (prop.ValueKind == JsonValueKind.Number && prop.TryGetDecimal(out var num))
            return num;

        if (prop.ValueKind == JsonValueKind.String &&
            decimal.TryParse(prop.GetString(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var parsed))
            return parsed;

        return null;
    }

    private async Task<string?> SendNewsGetAsync(
        string relativeUrl,
        string referer,
        CancellationToken cancellationToken)
    {
        await _newsGate.WaitAsync(cancellationToken);
        try
        {
            await EnsureCookieWarmupAsync(force: false, cancellationToken);
            await PaceNewsRequestAsync(cancellationToken);

            using var response = await SendNewsOnceAsync(relativeUrl, referer, cancellationToken);
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            {
                await EnsureCookieWarmupAsync(force: true, cancellationToken);
                await PaceNewsRequestAsync(cancellationToken);
                using var retry = await SendNewsOnceAsync(relativeUrl, referer, cancellationToken);
                return retry.IsSuccessStatusCode
                    ? await retry.Content.ReadAsStringAsync(cancellationToken)
                    : null;
            }

            return response.IsSuccessStatusCode
                ? await response.Content.ReadAsStringAsync(cancellationToken)
                : null;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "NSE announcements request failed for {Url}", relativeUrl);
            return null;
        }
        finally
        {
            _newsGate.Release();
        }
    }

    private async Task<HttpResponseMessage> SendNewsOnceAsync(
        string relativeUrl,
        string referer,
        CancellationToken cancellationToken)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, relativeUrl);
        req.Headers.TryAddWithoutValidation("Accept", "application/json, text/plain, */*");
        req.Headers.TryAddWithoutValidation("Accept-Language", "en-US,en;q=0.9");
        req.Headers.TryAddWithoutValidation("Referer", referer);
        _lastNewsRequestUtc = DateTimeOffset.UtcNow;
        return await httpClient.SendAsync(req, cancellationToken);
    }

    private async Task EnsureCookieWarmupAsync(bool force, CancellationToken cancellationToken)
    {
        if (!force && DateTimeOffset.UtcNow - _lastCookieWarmupUtc < CookieTtl)
            return;

        using var warmupReq = new HttpRequestMessage(HttpMethod.Get, "/");
        warmupReq.Headers.TryAddWithoutValidation("Accept", "text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8");
        warmupReq.Headers.TryAddWithoutValidation("Accept-Language", "en-US,en;q=0.9");

        using var resp = await httpClient.SendAsync(warmupReq, cancellationToken);
        _lastCookieWarmupUtc = DateTimeOffset.UtcNow;
        _lastNewsRequestUtc = DateTimeOffset.UtcNow;
        logger.LogDebug("NSE cookie warm-up completed with status {StatusCode}", (int)resp.StatusCode);
    }

    private async Task PaceNewsRequestAsync(CancellationToken cancellationToken)
    {
        var elapsed = DateTimeOffset.UtcNow - _lastNewsRequestUtc;
        if (elapsed < RequestPacing)
        {
            await Task.Delay(RequestPacing - elapsed, cancellationToken);
        }
    }

    private static IReadOnlyList<NseAnnouncementItem> ParseAnnouncements(string json)
    {
        var list = new List<NseAnnouncementItem>();
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Array)
                return list;

            foreach (var item in doc.RootElement.EnumerateArray())
            {
                var subject = ReadString(item, "subject") ?? ReadString(item, "desc");
                if (string.IsNullOrWhiteSpace(subject))
                    continue;

                var details = ReadString(item, "attchmntText") ?? string.Empty;
                var dateText = ReadString(item, "an_dt") ?? ReadString(item, "sort_date") ?? string.Empty;
                var fileUrl = ReadString(item, "attchmntFile");

                list.Add(new NseAnnouncementItem(
                    Subject: subject.Trim(),
                    Details: details.Trim(),
                    PublishedDateText: dateText.Trim(),
                    AttachmentUrl: string.IsNullOrWhiteSpace(fileUrl) ? null : fileUrl.Trim()));

                if (list.Count >= 6)
                    break;
            }
        }
        catch
        {
            // Ignore malformed NSE JSON
        }

        return list.AsReadOnly();
    }

    private static string? ReadString(JsonElement obj, string propertyName) =>
        obj.TryGetProperty(propertyName, out var prop) && prop.ValueKind == JsonValueKind.String
            ? prop.GetString()
            : null;
}
