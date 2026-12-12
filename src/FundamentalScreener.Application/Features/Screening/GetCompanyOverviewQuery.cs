// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using FundamentalScreener.Application.Abstractions;
using FundamentalScreener.Application.Common;

namespace FundamentalScreener.Application.Features.Screening;

public sealed record GetCompanyOverviewQuery(string Symbol);

public sealed class GetCompanyOverviewHandler(IScreenerDataSource dataSource)
{
    public async Task<Result<CompanyEnrichmentData>> HandleAsync(
        GetCompanyOverviewQuery query,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query.Symbol))
        {
            return Result<CompanyEnrichmentData>.Failure(
                new Error("Company.SymbolRequired", "Company symbol is required."));
        }

        var data = await dataSource.GetCompanyEnrichmentAsync(query.Symbol.Trim(), cancellationToken);
        if (data is null)
        {
            return Result<CompanyEnrichmentData>.Failure(
                new Error("Company.NotFound", $"Could not load company profile for '{query.Symbol}'."));
        }

        return Result<CompanyEnrichmentData>.Success(data);
    }
}
