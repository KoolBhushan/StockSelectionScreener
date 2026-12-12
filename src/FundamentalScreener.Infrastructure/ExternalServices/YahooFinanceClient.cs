// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using System.Text.Json;
using FundamentalScreener.Application.Abstractions;
using FundamentalScreener.Domain.ValueObjects;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FundamentalScreener.Infrastructure.ExternalServices;

/// <summary>
/// Typed HttpClient adapter for Yahoo Finance v8 chart JSON API (.NS with .BO fallback).
/// </summary>
public sealed class YahooFinanceClient(
    HttpClient httpClient,
    IOptions<YahooFinanceOptions> options,
    ILogger<YahooFinanceClient> logger) : IYahooFinanceClient
{
    private readonly YahooFinanceOptions _options = options.Value;

    public async Task<IReadOnlyList<OhlcvBar>> GetHistoricalBarsAsync(
        string symbol,
        string range,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(symbol))
            return [];

        var cleanSymbol = symbol.Trim().ToUpperInvariant();
        var candidates = cleanSymbol.Contains('.')
            ? new[] { cleanSymbol }
            : [$"{cleanSymbol}.NS", $"{cleanSymbol}.BO"];

        foreach (var ticker in candidates)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                var uri = $"/v8/finance/chart/{Uri.EscapeDataString(ticker)}?range={Uri.EscapeDataString(range)}&interval=1d";
                using var response = await httpClient.GetAsync(uri, cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    logger.LogDebug("Yahoo Finance returned {StatusCode} for {Ticker}", response.StatusCode, ticker);
                    continue;
                }

                await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

                var bars = ParseChartJson(doc);
                if (bars.Count > 0)
                {
                    if (_options.RequestDelayMs > 0)
                        await Task.Delay(_options.RequestDelayMs, cancellationToken);

                    return bars;
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Error fetching Yahoo Finance data for {Ticker}", ticker);
            }
        }

        return [];
    }

    private static List<OhlcvBar> ParseChartJson(JsonDocument doc)
    {
        if (!doc.RootElement.TryGetProperty("chart", out var chart) ||
            !chart.TryGetProperty("result", out var resultArr) ||
            resultArr.ValueKind != JsonValueKind.Array ||
            resultArr.GetArrayLength() == 0)
        {
            return [];
        }

        var first = resultArr[0];
        if (!first.TryGetProperty("timestamp", out var tsArr) ||
            tsArr.ValueKind != JsonValueKind.Array ||
            !first.TryGetProperty("indicators", out var indicators) ||
            !indicators.TryGetProperty("quote", out var quoteArr) ||
            quoteArr.ValueKind != JsonValueKind.Array ||
            quoteArr.GetArrayLength() == 0)
        {
            return [];
        }

        var quote = quoteArr[0];
        if (!quote.TryGetProperty("open", out var opens) ||
            !quote.TryGetProperty("high", out var highs) ||
            !quote.TryGetProperty("low", out var lows) ||
            !quote.TryGetProperty("close", out var closes) ||
            !quote.TryGetProperty("volume", out var volumes))
        {
            return [];
        }

        var count = tsArr.GetArrayLength();
        var bars = new List<OhlcvBar>(count);

        for (var i = 0; i < count; i++)
        {
            var o = ReadDecimal(opens, i);
            var h = ReadDecimal(highs, i);
            var l = ReadDecimal(lows, i);
            var c = ReadDecimal(closes, i);
            var v = ReadLong(volumes, i);

            if (!o.HasValue || !h.HasValue || !l.HasValue || !c.HasValue)
                continue;

            var unix = tsArr[i].GetInt64();
            var date = DateOnly.FromDateTime(DateTimeOffset.FromUnixTimeSeconds(unix).UtcDateTime);

            bars.Add(new OhlcvBar(
                date,
                Math.Round(o.Value, 2),
                Math.Round(h.Value, 2),
                Math.Round(l.Value, 2),
                Math.Round(c.Value, 2),
                v ?? 0L));
        }

        return bars;
    }

    private static decimal? ReadDecimal(JsonElement array, int index)
    {
        if (index >= array.GetArrayLength())
            return null;

        var el = array[index];
        return el.ValueKind == JsonValueKind.Number && el.TryGetDecimal(out var val) ? val : null;
    }

    private static long? ReadLong(JsonElement array, int index)
    {
        if (index >= array.GetArrayLength())
            return null;

        var el = array[index];
        return el.ValueKind == JsonValueKind.Number && el.TryGetInt64(out var val) ? val : null;
    }
}
