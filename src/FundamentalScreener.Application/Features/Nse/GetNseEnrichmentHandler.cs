// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Application.Abstractions;
using FundamentalScreener.Application.Common;
using FundamentalScreener.Domain.ValueObjects;

namespace FundamentalScreener.Application.Features.Nse;

public sealed class GetNseEnrichmentHandler(INseMarketDataClient nseClient)
{
    public Task<Result<NseStockEnrichment>> HandleAsync(
        string symbol,
        CancellationToken cancellationToken = default) =>
        FetchAsync(symbol, includeNews: true, cancellationToken);

    public Task<Result<NseStockEnrichment>> GetSnapshotAsync(
        string symbol,
        CancellationToken cancellationToken = default) =>
        FetchAsync(symbol, includeNews: false, cancellationToken);

    private async Task<Result<NseStockEnrichment>> FetchAsync(
        string symbol,
        bool includeNews,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(symbol))
        {
            return Result<NseStockEnrichment>.Failure(
                new Error("Nse.SymbolRequired", "NSE symbol is required."));
        }

        var normalized = NormalizeSymbol(symbol);

        try
        {
            var enrichment = includeNews
                ? await nseClient.GetEquityEnrichmentAsync(normalized, cancellationToken)
                : await nseClient.GetSnapshotAsync(normalized, cancellationToken);

            return enrichment is not null
                ? Result<NseStockEnrichment>.Success(enrichment)
                : Result<NseStockEnrichment>.Failure(
                    new Error("Nse.Unavailable", $"NSE data unavailable for {normalized} right now."));
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            return Result<NseStockEnrichment>.Failure(
                new Error("Nse.FetchFailed", $"NSE lookup failed for {normalized}: {ex.Message}"));
        }
    }

    private static string NormalizeSymbol(string symbol)
    {
        var normalized = symbol.Trim().ToUpperInvariant();
        if (normalized.EndsWith(".NS", StringComparison.OrdinalIgnoreCase) ||
            normalized.EndsWith(".BO", StringComparison.OrdinalIgnoreCase))
        {
            normalized = normalized[..^3];
        }

        return normalized;
    }
}
