// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Application.Abstractions;
using FundamentalScreener.Application.Common;
using FundamentalScreener.Domain.Services;

namespace FundamentalScreener.Application.Features.Technicals;

public sealed class RunTechnicalScanHandler(
    IYahooFinanceClient yahooClient,
    TechnicalIndicatorService indicatorService,
    TechnicalStrategyEvaluator strategyEvaluator,
    ITechnicalCache? technicalCache = null)
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(6);

    public async Task<Result<IReadOnlyList<TechnicalResultDto>>> HandleAsync(
        RunTechnicalScanQuery query,
        IProgress<string>? progress = null,
        CancellationToken cancellationToken = default)
    {
        if (query.Targets.Count == 0)
        {
            return Result<IReadOnlyList<TechnicalResultDto>>.Failure(
                new Error("Technical.NoTargets", "Add at least one stock to the watchlist or enter a symbol."));
        }

        var results = new List<TechnicalResultDto>(query.Targets.Count);

        for (var i = 0; i < query.Targets.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var target = query.Targets[i];
            var symbol = target.Symbol.Trim().ToUpperInvariant();
            var cacheKey = $"{symbol}_{query.Range}";

            IReadOnlyList<Domain.ValueObjects.OhlcvBar>? bars = null;
            var fromCache = false;

            if (!query.BypassCache && technicalCache is not null)
            {
                bars = await technicalCache.GetBarsAsync(cacheKey, cancellationToken);
                if (bars is { Count: > 0 })
                {
                    fromCache = true;
                }
            }

            if (bars is null || bars.Count == 0)
            {
                progress?.Report($"Fetching Yahoo Finance data ({i + 1}/{query.Targets.Count}): {symbol}...");
                bars = await yahooClient.GetHistoricalBarsAsync(symbol, query.Range, cancellationToken);
                if (bars.Count > 0 && technicalCache is not null)
                {
                    await technicalCache.SetBarsAsync(cacheKey, bars, CacheDuration, cancellationToken);
                }
            }
            else
            {
                progress?.Report($"Loaded {symbol} from 6h cache ({i + 1}/{query.Targets.Count})...");
            }

            if (bars.Count == 0)
                continue;

            var indicators = indicatorService.Compute(bars);
            var evaluations = strategyEvaluator.EvaluateAll(indicators, target.FundamentalScore);

            results.Add(new TechnicalResultDto(
                symbol,
                target.Name,
                target.FundamentalScore,
                target.Grade,
                bars,
                indicators,
                evaluations,
                fromCache));
        }

        if (results.Count == 0)
        {
            return Result<IReadOnlyList<TechnicalResultDto>>.Failure(
                new Error("Technical.NoData", "Could not fetch historical price data from Yahoo Finance for the requested symbol(s)."));
        }

        return Result<IReadOnlyList<TechnicalResultDto>>.Success(results.AsReadOnly());
    }
}
