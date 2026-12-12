// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using System.Globalization;
using System.Text;
using FundamentalScreener.Application.Abstractions;
using FundamentalScreener.Application.Features.Screening;

namespace FundamentalScreener.Infrastructure.Files;

public sealed class CsvReportExporter : IReportExporter
{
    public async Task ExportCsvAsync(
        string filePath,
        IReadOnlyList<StockResultDto> results,
        CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrWhiteSpace(directory))
            Directory.CreateDirectory(directory);

        var sb = new StringBuilder();
        sb.AppendLine("Rank,Symbol,Name,CompositeScore,Grade,GrowthScore,ProfitabilityScore,ValuationScore,BalanceSheetScore,CashFlowScore,GovernanceScore,CMP,MarketCapCr,PE,PB,DivYieldPct,ROE,ROCE,SalesGrowth5Y,ProfitGrowth5Y,DebtCr,CfoToPat5Y,PromoterHoldingPct,PledgedPct,LatestQtrPatCr,URL");

        foreach (var r in results)
        {
            cancellationToken.ThrowIfCancellationRequested();

            sb.AppendLine(string.Join(",",
                r.Rank,
                Escape(r.Symbol),
                Escape(r.Name),
                r.CompositeScore.ToString(CultureInfo.InvariantCulture),
                Escape(r.Grade),
                r.GrowthScore.ToString(CultureInfo.InvariantCulture),
                r.ProfitabilityScore.ToString(CultureInfo.InvariantCulture),
                r.ValuationScore.ToString(CultureInfo.InvariantCulture),
                r.BalanceSheetScore.ToString(CultureInfo.InvariantCulture),
                r.CashFlowScore.ToString(CultureInfo.InvariantCulture),
                r.GovernanceScore.ToString(CultureInfo.InvariantCulture),
                FormatDecimal(r.CurrentPrice),
                FormatDecimal(r.MarketCapCr),
                FormatDecimal(r.PriceToEarnings),
                FormatDecimal(r.PriceToBook),
                FormatDecimal(r.DividendYieldPct),
                FormatDecimal(r.ReturnOnEquityPct),
                FormatDecimal(r.ReturnOnCapitalEmployedPct),
                FormatDecimal(r.SalesGrowth5YrPct),
                FormatDecimal(r.ProfitGrowth5YrPct),
                FormatDecimal(r.DebtCr),
                FormatDecimal(r.CfoToPat5Yr),
                FormatDecimal(r.PromoterHoldingPct),
                FormatDecimal(r.PledgedPct),
                FormatDecimal(r.LatestQuarterPatCr),
                Escape(r.CompanyUrl)));
        }

        await File.WriteAllTextAsync(filePath, sb.ToString(), Encoding.UTF8, cancellationToken);
    }

    private static string FormatDecimal(decimal? value) =>
        value.HasValue ? value.Value.ToString(CultureInfo.InvariantCulture) : string.Empty;

    private static string Escape(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;

        return value.Contains(',') || value.Contains('"') || value.Contains('\n')
            ? $"\"{value.Replace("\"", "\"\"")}\""
            : value;
    }
}
