// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using FundamentalScreener.Application.Abstractions;
using FundamentalScreener.Domain.Entities;
using FundamentalScreener.Domain.ValueObjects;
using HtmlAgilityPack;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FundamentalScreener.Infrastructure.ExternalServices;

/// <summary>
/// Adapter communicating with Screener.in over HTTP using a cookie-backed typed HttpClient.
/// </summary>
public sealed partial class ScreenerInClient(
    HttpClient httpClient,
    IOptions<ScreenerInOptions> options,
    ILogger<ScreenerInClient> logger) : IScreenerDataSource
{
    private readonly ScreenerInOptions _options = options.Value;
    private readonly ConcurrentDictionary<string, string> _warehouseIds = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, decimal> _sectorPeCache = new(StringComparer.OrdinalIgnoreCase);

    public async Task<bool> LoginAsync(
        string username,
        string password,
        CancellationToken cancellationToken)
    {
        try
        {
            var loginPageHtml = await httpClient.GetStringAsync("/login/", cancellationToken);
            var doc = new HtmlDocument();
            doc.LoadHtml(loginPageHtml);

            var csrfNode = doc.DocumentNode.SelectSingleNode("//input[@name='csrfmiddlewaretoken']");
            var csrfToken = csrfNode?.GetAttributeValue("value", string.Empty) ?? string.Empty;

            if (string.IsNullOrWhiteSpace(csrfToken))
            {
                logger.LogWarning("Could not locate CSRF token on Screener.in login page.");
                return false;
            }

            using var content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["csrfmiddlewaretoken"] = csrfToken,
                ["username"] = username,
                ["password"] = password
            });

            using var request = new HttpRequestMessage(HttpMethod.Post, "/login/")
            {
                Content = content
            };
            request.Headers.Referrer = new Uri(new Uri(_options.BaseUrl), "/login/");

            using var response = await httpClient.SendAsync(request, cancellationToken);
            var finalUri = response.RequestMessage?.RequestUri?.AbsolutePath ?? string.Empty;

            // If redirected away from /login/, authentication succeeded.
            var success = response.IsSuccessStatusCode && !finalUri.Contains("/login/", StringComparison.OrdinalIgnoreCase);
            logger.LogInformation("Screener.in login outcome: {Success}", success);
            return success;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Screener.in login failed due to an unexpected error.");
            return false;
        }
    }

    public async Task<IReadOnlyList<StockAnalysis>> RunScreenAsync(
        string query,
        int maxStocks,
        CancellationToken cancellationToken)
    {
        var results = new List<StockAnalysis>();
        var page = 1;
        const int limit = 50;

        while (results.Count < maxStocks)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var encodedQuery = Uri.EscapeDataString(query);
            var requestUri = $"/screen/raw/?query={encodedQuery}&limit={limit}&page={page}";

            using var response = await httpClient.GetAsync(requestUri, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Screen query returned HTTP {StatusCode}", response.StatusCode);
                break;
            }

            var finalPath = response.RequestMessage?.RequestUri?.AbsolutePath ?? string.Empty;
            if (finalPath.Contains("/login/", StringComparison.OrdinalIgnoreCase) ||
                finalPath.Contains("/register/", StringComparison.OrdinalIgnoreCase))
            {
                logger.LogWarning("Screener.in redirected to authentication page.");
                break;
            }

            var html = await response.Content.ReadAsStringAsync(cancellationToken);
            var doc = new HtmlDocument();
            doc.LoadHtml(html);

            var table = doc.DocumentNode.SelectSingleNode("//table");
            if (table is null)
            {
                break;
            }

            var pageItems = ParseScreenTable(table);
            if (pageItems.Count == 0)
            {
                break;
            }

            results.AddRange(pageItems);

            var nextPageExists = doc.DocumentNode.SelectSingleNode(
                $"//a[contains(@class,'next') or contains(@href,'page={page + 1}')]") is not null;

            if (!nextPageExists || pageItems.Count < limit || results.Count >= maxStocks)
            {
                break;
            }

            page++;
            await Task.Delay(_options.RequestDelayMs, cancellationToken);
        }

        return results.Take(maxStocks).ToList().AsReadOnly();
    }

    public async Task<CompanyEnrichmentData?> GetCompanyEnrichmentAsync(
        string symbol,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(symbol))
            return null;

        await Task.Delay(_options.RequestDelayMs, cancellationToken);

        try
        {
            using var response = await httpClient.GetAsync($"/company/{Uri.EscapeDataString(symbol)}/", cancellationToken);
            if (!response.IsSuccessStatusCode)
                return null;

            var html = await response.Content.ReadAsStringAsync(cancellationToken);
            var parsed = ParseCompanyPage(html);

            var doc = new HtmlDocument();
            doc.LoadHtml(html);
            var warehouseId = doc.DocumentNode
                .SelectSingleNode("//*[@data-warehouse-id]")
                ?.GetAttributeValue("data-warehouse-id", string.Empty);
            if (!string.IsNullOrWhiteSpace(warehouseId))
            {
                _warehouseIds[symbol.Trim()] = warehouseId.Trim();
            }

            if (parsed.SectorPe.HasValue)
            {
                _sectorPeCache[symbol.Trim().ToUpperInvariant()] = parsed.SectorPe.Value;
            }

            return parsed;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to fetch company enrichment for {Symbol}", symbol);
            return null;
        }
    }

    public async Task<decimal?> GetSectorPeAsync(
        string symbol,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(symbol))
            return null;

        var key = symbol.Trim().ToUpperInvariant();
        if (_sectorPeCache.TryGetValue(key, out var cached))
            return cached;

        try
        {
            if (!_warehouseIds.TryGetValue(key, out var warehouseId) || string.IsNullOrWhiteSpace(warehouseId))
            {
                await GetCompanyEnrichmentAsync(key, cancellationToken);
                if (_sectorPeCache.TryGetValue(key, out cached))
                    return cached;

                _warehouseIds.TryGetValue(key, out warehouseId);
            }

            if (string.IsNullOrWhiteSpace(warehouseId))
                return null;

            using var req = new HttpRequestMessage(HttpMethod.Get, $"/api/company/{Uri.EscapeDataString(warehouseId)}/peers/");
            req.Headers.TryAddWithoutValidation("X-Requested-With", "XMLHttpRequest");
            req.Headers.TryAddWithoutValidation("Referer", $"https://www.screener.in/company/{Uri.EscapeDataString(key)}/");

            using var resp = await httpClient.SendAsync(req, cancellationToken);
            if (!resp.IsSuccessStatusCode)
                return null;

            var peersHtml = await resp.Content.ReadAsStringAsync(cancellationToken);
            var medianPe = ParsePeersMedianPe(peersHtml);
            if (medianPe.HasValue)
            {
                _sectorPeCache[key] = medianPe.Value;
            }

            return medianPe;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogDebug(ex, "Failed fetching sector P/E for {Symbol}", symbol);
            return null;
        }
    }

    private static decimal? ParsePeersMedianPe(string peersHtml)
    {
        if (string.IsNullOrWhiteSpace(peersHtml))
            return null;

        var doc = new HtmlDocument();
        doc.LoadHtml(peersHtml);
        return ParsePeersMedianPeFromTable(doc.DocumentNode.SelectSingleNode("//table"));
    }

    private static decimal? ParsePeersMedianPeFromTable(HtmlNode? table)
    {
        if (table is null)
            return null;

        var headerCells = table.SelectNodes(".//thead//th") ?? table.SelectNodes(".//tr[th]/th");
        if (headerCells is null)
            return null;

        var peIndex = -1;
        for (var i = 0; i < headerCells.Count; i++)
        {
            var headerText = WhitespaceRegex().Replace(HtmlEntity.DeEntitize(headerCells[i].InnerText), " ").Trim();
            if (headerText.Contains("P/E", StringComparison.OrdinalIgnoreCase))
            {
                peIndex = i;
                break;
            }
        }

        if (peIndex < 0)
            return null;

        var rows = table.SelectNodes(".//tr");
        if (rows is null)
            return null;

        var peerPes = new List<decimal>();
        foreach (var row in rows)
        {
            var cells = row.SelectNodes("./td");
            if (cells is null || cells.Count <= peIndex)
                continue;

            var rowLabel = HtmlEntity.DeEntitize(cells[0].InnerText).Trim();
            var peVal = ParseDecimal(cells[peIndex].InnerText);
            if (!peVal.HasValue || peVal.Value <= 0m)
                continue;

            if (rowLabel.Contains("Median", StringComparison.OrdinalIgnoreCase))
                return Math.Round(peVal.Value, 1);

            peerPes.Add(peVal.Value);
        }

        if (peerPes.Count == 0)
            return null;

        peerPes.Sort();
        var mid = peerPes.Count / 2;
        var median = peerPes.Count % 2 == 1
            ? peerPes[mid]
            : (peerPes[mid - 1] + peerPes[mid]) / 2m;
        return Math.Round(median, 1);
    }

    private List<StockAnalysis> ParseScreenTable(HtmlNode table)
    {
        var headers = new List<string>();
        HtmlNode? headerRow = table.SelectSingleNode(".//thead/tr")
                              ?? table.SelectSingleNode(".//tr[th]");

        if (headerRow is not null)
        {
            foreach (var cell in headerRow.SelectNodes("th|td") ?? Enumerable.Empty<HtmlNode>())
            {
                headers.Add(NormalizeHeader(HtmlEntity.DeEntitize(cell.InnerText)));
            }
        }

        var items = new List<StockAnalysis>();
        var rows = table.SelectNodes(".//tbody/tr") ?? table.SelectNodes(".//tr");
        if (rows is null)
            return items;

        foreach (var tr in rows)
        {
            if (tr == headerRow)
                continue;

            var cells = tr.SelectNodes("td|th");
            if (cells is null || cells.Count == 0)
                continue;

            var firstText = HtmlEntity.DeEntitize(cells[0].InnerText).Trim();
            if (firstText is "S.No." or "S.No")
                continue;

            var name = string.Empty;
            var symbol = string.Empty;
            var companyUrl = string.Empty;
            var rowValues = new Dictionary<string, decimal?>(StringComparer.OrdinalIgnoreCase);

            for (var i = 0; i < cells.Count; i++)
            {
                var cell = cells[i];
                var colName = i < headers.Count ? headers[i] : $"col_{i}";
                var link = cell.SelectSingleNode(".//a[@href]");
                var href = link?.GetAttributeValue("href", string.Empty) ?? string.Empty;

                if (link is not null && href.Contains("/company/", StringComparison.OrdinalIgnoreCase))
                {
                    name = HtmlEntity.DeEntitize(link.InnerText).Trim();
                    companyUrl = href.StartsWith("http", StringComparison.OrdinalIgnoreCase)
                        ? href
                        : $"{_options.BaseUrl.TrimEnd('/')}{href}";

                    var match = CompanySlugRegex().Match(href);
                    symbol = match.Success ? Uri.UnescapeDataString(match.Groups[1].Value) : string.Empty;
                }
                else if (colName is not ("S.No." or "S.No" or ""))
                {
                    rowValues[colName] = ParseDecimal(HtmlEntity.DeEntitize(cell.InnerText));
                }
            }

            if (string.IsNullOrWhiteSpace(name))
                continue;

            var metrics = MapMetrics(rowValues);
            items.Add(new StockAnalysis(symbol, name, companyUrl, metrics));
        }

        return items;
    }

    private static FundamentalMetrics MapMetrics(Dictionary<string, decimal?> row)
    {
        decimal? Get(params string[] keys)
        {
            foreach (var key in keys)
            {
                if (row.TryGetValue(key, out var val))
                    return val;
            }
            return null;
        }

        return new FundamentalMetrics
        {
            CurrentPrice = Get("CMP", "CMPRs.", "CMP Rs.", "Current Price"),
            MarketCapCr = Get("Mar Cap", "Mar CapRs.Cr.", "Mar Cap Rs.Cr.", "Market Capitalization", "Market Cap"),
            PriceToEarnings = Get("P/E", "Price to Earning", "PE"),
            PriceToBook = Get("CMP / BV", "Price to book value", "P/B"),
            DividendYieldPct = Get("Div Yld", "Dividend yield", "Div Yield"),
            ReturnOnEquityPct = Get("ROE", "ROE %", "Return on equity"),
            ReturnOnCapitalEmployedPct = Get("ROCE", "ROCE %", "Return on capital employed"),
            SalesGrowth5YrPct = Get("Sales Var 5Yrs", "Sales growth 5Years", "Sales growth"),
            ProfitGrowth5YrPct = Get("Profit Var 5Yrs", "Profit growth 5Years", "Profit growth"),
            DebtToEquity = Get("Debt to equity", "D/E"),
            DebtCr = Get("Debt", "DebtRs.Cr.", "Debt Rs.Cr."),
            AssetsCr = Get("Assets", "AssetsRs.Cr.", "Assets Rs.Cr."),
            CurrentRatio = Get("Current ratio", "CR"),
            InterestCoverage = Get("Interest coverage ratio", "Interest coverage"),
            OperatingProfitMarginPct = Get("OPM", "OPM %"),
            NetProfitMarginPct = Get("NPM", "NPM %"),
            PegRatio = Get("PEG Ratio", "PEG"),
            PromoterHoldingPct = Get("Promoter holding", "Promoter %"),
            PledgedPct = Get("Pledged percentage", "Pledged %"),
            LatestQuarterPatCr = Get("NP Qtr", "Latest Qtr PAT")
        };
    }

    private static string NormalizeHeader(string rawHeader)
    {
        if (string.IsNullOrWhiteSpace(rawHeader))
            return string.Empty;

        // Screener.in places units like "Rs.Cr." or "Rs." on separate lines above the column name.
        var lines = rawHeader
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(line => line is not ("Rs." or "Rs.Cr." or "Cr." or "%"));

        return string.Join(" ", lines).Trim();
    }

    private static CompanyEnrichmentData ParseCompanyPage(string html)
    {
        var doc = new HtmlDocument();
        doc.LoadHtml(html);

        var cfoVals = ExtractRowSeries(doc, "cash-flow", "Cash from Operating Activity", excludeTtm: true);
        var patVals = ExtractRowSeries(doc, "profit-loss", "Net Profit", excludeTtm: true);

        decimal? cfoToPat5Yr = null;
        if (cfoVals.Count >= 3 && patVals.Count >= 3)
        {
            var n = Math.Min(5, Math.Min(cfoVals.Count, patVals.Count));
            var sumCfo = cfoVals.TakeLast(n).Sum();
            var sumPat = patVals.TakeLast(n).Sum();
            if (sumPat > 0m)
                cfoToPat5Yr = Math.Round(sumCfo / sumPat, 2, MidpointRounding.AwayFromZero);
        }

        var qtrPat = ExtractRowSeries(doc, "quarters", "Net Profit", excludeTtm: false);
        decimal? latestQuarterPatCr = qtrPat.Count > 0 ? qtrPat[^1] : null;

        var promoters = ExtractRowSeries(doc, "shareholding", "Promoters", excludeTtm: false);
        decimal? promoterPct = promoters.Count > 0 ? promoters[^1] : null;

        var pledged = ExtractRowSeries(doc, "shareholding", "Pledged", excludeTtm: false);
        decimal? pledgedPct = pledged.Count > 0 ? pledged[^1] : null;

        var pros = doc.DocumentNode
            .SelectNodes("//div[contains(@class,'pros')]//li")
            ?.Select(li => HtmlEntity.DeEntitize(li.InnerText).Trim())
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .ToList() ?? [];

        var cons = doc.DocumentNode
            .SelectNodes("//div[contains(@class,'cons')]//li")
            ?.Select(li => HtmlEntity.DeEntitize(li.InnerText).Trim())
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .ToList() ?? [];

        var aboutNode = doc.DocumentNode.SelectSingleNode("//div[contains(@class,'about')]");
        string? about = null;
        if (aboutNode is not null)
        {
            var rawAbout = HtmlEntity.DeEntitize(aboutNode.InnerText);
            about = CitationRegex().Replace(rawAbout, string.Empty);
            about = WhitespaceRegex().Replace(about, " ").Trim();
            if (string.IsNullOrWhiteSpace(about))
                about = null;
        }

        var sectorLinks = doc.DocumentNode.SelectNodes("//section[@id='peers']//p[contains(@class,'sub')]//a");
        string? sector = null;
        if (sectorLinks is not null && sectorLinks.Count > 0)
        {
            var parts = sectorLinks
                .Select(a => HtmlEntity.DeEntitize(a.InnerText).Trim())
                .Where(s => !string.IsNullOrWhiteSpace(s));
            sector = string.Join(" · ", parts);
        }

        var topRatios = ParseTopRatios(doc);
        var sectorPe = GetRatio(topRatios, "Industry PE", "Sector PE")
                       ?? ParsePeersMedianPeFromTable(doc.DocumentNode.SelectSingleNode("//section[@id='peers']//table"));
        var salesGrowth5Y = ExtractCompoundedGrowth5Y(doc, "Compounded Sales Growth");
        var profitGrowth5Y = ExtractCompoundedGrowth5Y(doc, "Compounded Profit Growth");

        var borrowings = ExtractLatestValue(doc, "balance-sheet", "Borrowings");
        var equityCapital = ExtractLatestValue(doc, "balance-sheet", "Equity Capital");
        var reserves = ExtractLatestValue(doc, "balance-sheet", "Reserves");
        var totalEquity = (equityCapital ?? 0m) + (reserves ?? 0m);
        var computedDebtToEquity = borrowings.HasValue && totalEquity > 0m
            ? Math.Round(borrowings.Value / totalEquity, 2)
            : (decimal?)null;

        var operatingProfit = ExtractLatestValue(doc, "profit-loss", "Operating Profit");
        var interest = ExtractLatestValue(doc, "profit-loss", "Interest");
        var computedInterestCoverage = operatingProfit.HasValue && interest is > 0m
            ? Math.Round(operatingProfit.Value / interest.Value, 2)
            : (decimal?)null;

        var latestAnnualPat = ExtractLatestValue(doc, "profit-loss", "Net Profit");
        var computedRoe = latestAnnualPat.HasValue && totalEquity > 0m
            ? Math.Round((latestAnnualPat.Value / totalEquity) * 100m, 1)
            : (decimal?)null;

        var resolvedPledgedPct = pledgedPct ?? GetRatio(topRatios, "Pledged percentage");
        if (!resolvedPledgedPct.HasValue && promoterPct.HasValue)
            resolvedPledgedPct = 0m;

        var metrics = new FundamentalMetrics
        {
            MarketCapCr = GetRatio(topRatios, "Market Cap"),
            CurrentPrice = GetRatio(topRatios, "Current Price"),
            PriceToEarnings = GetRatio(topRatios, "Stock P/E", "P/E"),
            PriceToBook = ComputePriceToBook(GetRatio(topRatios, "Current Price"), GetRatio(topRatios, "Book Value")),
            DividendYieldPct = GetRatio(topRatios, "Dividend Yield"),
            ReturnOnCapitalEmployedPct = GetRatio(topRatios, "ROCE"),
            ReturnOnEquityPct = GetRatio(topRatios, "ROE") ?? computedRoe,
            DebtToEquity = GetRatio(topRatios, "Debt to equity") ?? computedDebtToEquity,
            DebtCr = GetRatio(topRatios, "Debt") ?? borrowings,
            CurrentRatio = GetRatio(topRatios, "Current ratio"),
            InterestCoverage = GetRatio(topRatios, "Interest Coverage") ?? computedInterestCoverage,
            SalesGrowth5YrPct = salesGrowth5Y,
            ProfitGrowth5YrPct = profitGrowth5Y,
            CfoToPat5Yr = cfoToPat5Yr,
            PromoterHoldingPct = promoterPct,
            PledgedPct = resolvedPledgedPct,
            LatestQuarterPatCr = latestQuarterPatCr
        };

        return new CompanyEnrichmentData(
            cfoToPat5Yr,
            promoterPct,
            resolvedPledgedPct,
            latestQuarterPatCr,
            pros.AsReadOnly(),
            cons.AsReadOnly(),
            about,
            sector,
            metrics,
            sectorPe);
    }

    private static Dictionary<string, decimal?> ParseTopRatios(HtmlDocument doc)
    {
        var map = new Dictionary<string, decimal?>(StringComparer.OrdinalIgnoreCase);
        var items = doc.DocumentNode.SelectNodes("//ul[@id='top-ratios']/li");
        if (items is null)
            return map;

        foreach (var li in items)
        {
            var nameNode = li.SelectSingleNode(".//span[contains(@class,'name')]");
            var valNode = li.SelectSingleNode(".//span[contains(@class,'value')]//span[contains(@class,'number')]")
                          ?? li.SelectSingleNode(".//span[contains(@class,'number')]");

            if (nameNode is null || valNode is null)
                continue;

            var key = HtmlEntity.DeEntitize(nameNode.InnerText).Trim();
            var val = ParseDecimal(HtmlEntity.DeEntitize(valNode.InnerText));
            if (!string.IsNullOrWhiteSpace(key))
                map[key] = val;
        }

        return map;
    }

    private static decimal? GetRatio(Dictionary<string, decimal?> map, params string[] keys)
    {
        foreach (var k in keys)
        {
            if (map.TryGetValue(k, out var val) && val.HasValue)
                return val;
        }
        return null;
    }

    private static decimal? ComputePriceToBook(decimal? cmp, decimal? bookValue) =>
        cmp.HasValue && bookValue is > 0m ? Math.Round(cmp.Value / bookValue.Value, 2) : null;

    private static decimal? ExtractCompoundedGrowth5Y(HtmlDocument doc, string tableTitle)
    {
        var tables = doc.DocumentNode.SelectNodes("//table[contains(@class,'ranges-table')]");
        if (tables is null)
            return null;

        foreach (var table in tables)
        {
            var header = table.SelectSingleNode(".//th");
            if (header is null || !HtmlEntity.DeEntitize(header.InnerText).Contains(tableTitle, StringComparison.OrdinalIgnoreCase))
                continue;

            foreach (var tr in table.SelectNodes(".//tr") ?? Enumerable.Empty<HtmlNode>())
            {
                var tds = tr.SelectNodes("td");
                if (tds is { Count: >= 2 } &&
                    HtmlEntity.DeEntitize(tds[0].InnerText).Contains("5 Years", StringComparison.OrdinalIgnoreCase))
                {
                    return ParseDecimal(HtmlEntity.DeEntitize(tds[1].InnerText));
                }
            }
        }

        return null;
    }

    private static decimal? ExtractLatestValue(
        HtmlDocument doc,
        string sectionId,
        string rowPrefix,
        bool excludeTtm = false)
    {
        var series = ExtractRowSeries(doc, sectionId, rowPrefix, excludeTtm);
        return series.Count > 0 ? series[^1] : null;
    }

    private static List<decimal> ExtractRowSeries(
        HtmlDocument doc,
        string sectionId,
        string rowPrefix,
        bool excludeTtm)
    {
        var table = doc.DocumentNode.SelectSingleNode($"//section[@id='{sectionId}']//table");
        if (table is null)
            return [];

        var headers = new List<string>();
        var headerCells = table.SelectNodes(".//thead/tr/th|.//thead/tr/td");
        if (headerCells is not null)
        {
            foreach (var h in headerCells)
                headers.Add(HtmlEntity.DeEntitize(h.InnerText).Trim());
        }

        var rows = table.SelectNodes(".//tbody/tr") ?? table.SelectNodes(".//tr");
        if (rows is null)
            return [];

        foreach (var tr in rows)
        {
            var cells = tr.SelectNodes("td|th");
            if (cells is null || cells.Count <= 1)
                continue;

            var label = HtmlEntity.DeEntitize(cells[0].InnerText).Trim().TrimEnd('+').Trim();
            if (!label.StartsWith(rowPrefix, StringComparison.OrdinalIgnoreCase))
                continue;

            var values = new List<decimal>();
            for (var i = 1; i < cells.Count; i++)
            {
                if (excludeTtm && i < headers.Count && headers[i].Contains("TTM", StringComparison.OrdinalIgnoreCase))
                    continue;

                var num = ParseDecimal(HtmlEntity.DeEntitize(cells[i].InnerText));
                if (num.HasValue)
                    values.Add(num.Value);
            }

            return values;
        }

        return [];
    }

    private static decimal? ParseDecimal(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return null;

        var cleaned = raw.Replace(",", string.Empty)
                         .Replace("%", string.Empty)
                         .Replace("â‚¹", string.Empty)
                         .Trim();

        if (cleaned is "-" or "" or "N/A")
            return null;

        return decimal.TryParse(cleaned, NumberStyles.Any, CultureInfo.InvariantCulture, out var value)
            ? value
            : null;
    }

    [GeneratedRegex(@"/company/([^/]+)/", RegexOptions.IgnoreCase)]
    private static partial Regex CompanySlugRegex();

    [GeneratedRegex(@"\[\d+\]")]
    private static partial Regex CitationRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();
}
