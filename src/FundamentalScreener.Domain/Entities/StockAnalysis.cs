// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Domain.ValueObjects;

namespace FundamentalScreener.Domain.Entities;

/// <summary>
/// Aggregate representing a screened company and its fundamental analysis.
/// </summary>
public sealed class StockAnalysis
{
    private readonly List<string> _pros = [];
    private readonly List<string> _cons = [];

    public string Symbol { get; }
    public string Name { get; }
    public string CompanyUrl { get; }
    public string? About { get; private set; }
    public string? Sector { get; private set; }
    public FundamentalMetrics Metrics { get; private set; }
    public ScoreBreakdown? Score { get; private set; }
    public IReadOnlyList<string> Pros => _pros.AsReadOnly();
    public IReadOnlyList<string> Cons => _cons.AsReadOnly();
    public bool IsEnriched { get; private set; }

    public StockAnalysis(
        string symbol,
        string name,
        string companyUrl,
        FundamentalMetrics metrics)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Company name is required.", nameof(name));

        Symbol = string.IsNullOrWhiteSpace(symbol) ? name.Trim().ToUpperInvariant() : symbol.Trim();
        Name = name.Trim();
        CompanyUrl = companyUrl?.Trim() ?? string.Empty;
        Metrics = metrics ?? throw new ArgumentNullException(nameof(metrics));
    }

    public void ApplyScore(ScoreBreakdown score)
    {
        Score = score ?? throw new ArgumentNullException(nameof(score));
    }

    public void ApplyEnrichment(
        decimal? cfoToPat5Yr,
        decimal? promoterHoldingPct,
        decimal? pledgedPct,
        decimal? latestQuarterPatCr,
        IEnumerable<string> pros,
        IEnumerable<string> cons,
        string? about = null,
        string? sector = null)
    {
        Metrics = Metrics with
        {
            CfoToPat5Yr = cfoToPat5Yr ?? Metrics.CfoToPat5Yr,
            PromoterHoldingPct = promoterHoldingPct ?? Metrics.PromoterHoldingPct,
            PledgedPct = pledgedPct ?? Metrics.PledgedPct,
            LatestQuarterPatCr = latestQuarterPatCr ?? Metrics.LatestQuarterPatCr
        };

        if (!string.IsNullOrWhiteSpace(about))
            About = about.Trim();

        if (!string.IsNullOrWhiteSpace(sector))
            Sector = sector.Trim();

        _pros.Clear();
        _pros.AddRange(pros.Where(p => !string.IsNullOrWhiteSpace(p)));

        _cons.Clear();
        _cons.AddRange(cons.Where(c => !string.IsNullOrWhiteSpace(c)));

        IsEnriched = true;
    }
}
