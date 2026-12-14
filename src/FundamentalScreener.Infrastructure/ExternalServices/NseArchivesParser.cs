// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using System.Globalization;

namespace FundamentalScreener.Infrastructure.ExternalServices;

public sealed record NseBhavRow(
    string Symbol,
    string Series,
    DateOnly? TradeDate,
    decimal? PrevClose,
    decimal? ClosePrice,
    decimal? AvgPriceVwap,
    long? TradedQty,
    long? DeliveryQty,
    decimal? DeliveryPct);

public sealed record NseSecBandRow(
    string Symbol,
    string Series,
    decimal? BandPct,
    bool IsDynamicBand);

/// <summary>
/// Parses NSE Archives daily CSV files (<c>sec_bhavdata_full_*.csv</c> and <c>sec_list.csv</c>),
/// handling NSE's leading-space padding, hyphen placeholders, and <c>EQ</c> series preference.
/// </summary>
public static class NseArchivesParser
{
    public static Dictionary<string, NseBhavRow> ParseBhavdata(string csvContent)
    {
        var map = new Dictionary<string, NseBhavRow>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(csvContent))
            return map;

        using var reader = new StringReader(csvContent);
        var headerLine = reader.ReadLine();
        if (headerLine is null)
            return map;

        var headers = SplitCsvLine(headerLine);
        var idxSymbol = FindCol(headers, "SYMBOL");
        var idxSeries = FindCol(headers, "SERIES");
        var idxDate = FindCol(headers, "DATE1");
        var idxPrevClose = FindCol(headers, "PREV_CLOSE");
        var idxClose = FindCol(headers, "CLOSE_PRICE");
        var idxAvgPrice = FindCol(headers, "AVG_PRICE");
        var idxTradedQty = FindCol(headers, "TTL_TRD_QNTY");
        var idxDelivQty = FindCol(headers, "DELIV_QTY");
        var idxDelivPer = FindCol(headers, "DELIV_PER");

        if (idxSymbol < 0 || idxSeries < 0)
            return map;

        while (reader.ReadLine() is { } line)
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;

            var cols = SplitCsvLine(line);
            var symbol = GetCol(cols, idxSymbol);
            var series = GetCol(cols, idxSeries);
            if (string.IsNullOrWhiteSpace(symbol) || string.IsNullOrWhiteSpace(series))
                continue;

            var row = new NseBhavRow(
                Symbol: symbol.ToUpperInvariant(),
                Series: series.ToUpperInvariant(),
                TradeDate: ParseNseDate(GetCol(cols, idxDate)),
                PrevClose: ParseDecimal(GetCol(cols, idxPrevClose)),
                ClosePrice: ParseDecimal(GetCol(cols, idxClose)),
                AvgPriceVwap: ParseDecimal(GetCol(cols, idxAvgPrice)),
                TradedQty: ParseInt64(GetCol(cols, idxTradedQty)),
                DeliveryQty: ParseInt64(GetCol(cols, idxDelivQty)),
                DeliveryPct: ParseDecimal(GetCol(cols, idxDelivPer)));

            if (!map.TryGetValue(row.Symbol, out var existing) ||
                (!existing.Series.Equals("EQ", StringComparison.OrdinalIgnoreCase) &&
                 row.Series.Equals("EQ", StringComparison.OrdinalIgnoreCase)))
            {
                map[row.Symbol] = row;
            }
        }

        return map;
    }

    public static Dictionary<string, NseSecBandRow> ParseSecList(string csvContent)
    {
        var map = new Dictionary<string, NseSecBandRow>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(csvContent))
            return map;

        using var reader = new StringReader(csvContent);
        var headerLine = reader.ReadLine();
        if (headerLine is null)
            return map;

        var headers = SplitCsvLine(headerLine);
        var idxSymbol = FindCol(headers, "Symbol");
        var idxSeries = FindCol(headers, "Series");
        var idxBand = FindCol(headers, "Band");

        if (idxSymbol < 0 || idxBand < 0)
            return map;

        while (reader.ReadLine() is { } line)
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;

            var cols = SplitCsvLine(line);
            var symbol = GetCol(cols, idxSymbol);
            var series = GetCol(cols, idxSeries);
            if (string.IsNullOrWhiteSpace(symbol))
                continue;

            var bandRaw = GetCol(cols, idxBand);
            var bandPct = ParseDecimal(bandRaw);
            var isDynamic = bandPct is null || bandPct <= 0m;

            var row = new NseSecBandRow(
                Symbol: symbol.ToUpperInvariant(),
                Series: string.IsNullOrWhiteSpace(series) ? "EQ" : series.ToUpperInvariant(),
                BandPct: isDynamic ? null : bandPct,
                IsDynamicBand: isDynamic);

            if (!map.TryGetValue(row.Symbol, out var existing) ||
                (!existing.Series.Equals("EQ", StringComparison.OrdinalIgnoreCase) &&
                 row.Series.Equals("EQ", StringComparison.OrdinalIgnoreCase)))
            {
                map[row.Symbol] = row;
            }
        }

        return map;
    }

    public static (decimal? Lower, decimal? Upper) ComputeCircuitLimits(decimal? referencePrice, decimal? bandPct)
    {
        if (referencePrice is not > 0m || bandPct is not > 0m)
            return (null, null);

        var factor = bandPct.Value / 100m;
        return (
            Math.Round(referencePrice.Value * (1m - factor), 2),
            Math.Round(referencePrice.Value * (1m + factor), 2));
    }

    public static IReadOnlyList<(string Symbol, string Name)> ParseNifty50List(string csvContent)
    {
        var list = new List<(string Symbol, string Name)>();
        if (string.IsNullOrWhiteSpace(csvContent))
            return list;

        using var reader = new StringReader(csvContent);
        var headerLine = reader.ReadLine();
        if (headerLine is null)
            return list;

        var headers = SplitCsvLine(headerLine);
        var idxSymbol = FindCol(headers, "Symbol");
        var idxName = FindCol(headers, "Company Name");
        if (idxSymbol < 0)
            return list;

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        while (reader.ReadLine() is { } line)
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;

            var cols = SplitCsvLine(line);
            var symbol = GetCol(cols, idxSymbol).ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(symbol) || !seen.Add(symbol))
                continue;

            var name = idxName >= 0 ? GetCol(cols, idxName) : symbol;
            list.Add((symbol, string.IsNullOrWhiteSpace(name) ? symbol : name));
        }

        return list.AsReadOnly();
    }

    private static List<string> SplitCsvLine(string line)
    {
        var result = new List<string>();
        var current = new System.Text.StringBuilder();
        var inQuotes = false;

        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (c == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    current.Append('"');
                    i++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }
            }
            else if (c == ',' && !inQuotes)
            {
                result.Add(current.ToString().Trim());
                current.Clear();
            }
            else
            {
                current.Append(c);
            }
        }

        result.Add(current.ToString().Trim());
        return result;
    }

    private static int FindCol(IReadOnlyList<string> headers, string name)
    {
        for (var i = 0; i < headers.Count; i++)
        {
            if (headers[i].Equals(name, StringComparison.OrdinalIgnoreCase))
                return i;
        }
        return -1;
    }

    private static string GetCol(IReadOnlyList<string> cols, int index) =>
        index >= 0 && index < cols.Count ? cols[index].Trim() : string.Empty;

    private static DateOnly? ParseNseDate(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw) || raw == "-")
            return null;

        return DateOnly.TryParseExact(
            raw.Trim(),
            ["dd-MMM-yyyy", "d-MMM-yyyy", "yyyy-MM-dd"],
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var dt)
            ? dt
            : null;
    }

    private static decimal? ParseDecimal(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw) || raw == "-")
            return null;

        return decimal.TryParse(raw.Replace(",", string.Empty).Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out var v)
            ? v
            : null;
    }

    private static long? ParseInt64(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw) || raw == "-")
            return null;

        return long.TryParse(raw.Replace(",", string.Empty).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var v)
            ? v
            : null;
    }
}
